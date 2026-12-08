using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class VeterinerService : IVeterinerService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    // UserManager da aynı ApplicationDbContext'i kullanır; bu yüzden hesap ve veteriner kaydı
    // tek bir transaction içinde birlikte kaydedilebilir (biri başarısız olursa ikisi de geri alınır).
    public VeterinerService(ApplicationDbContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    public Task<List<Veteriner>> ListeleAsync()
    {
        return _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Kullanici)
            .Include(v => v.VeterinerUzmanliklari).ThenInclude(vu => vu.Uzmanlik)
            .Include(v => v.VeterinerHizmetleri).ThenInclude(vh => vh.Hizmet)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
    }

    public Task<List<VeterinerDto>> DtoListesiAsync()
    {
        // Select ile yalnızca gereken alanlar okunur; EF bunu tek SQL sorgusuna çevirir.
        return _db.Veterinerler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.KlinikId,
                v.Klinik!.Ad,
                v.VeterinerUzmanliklari.Select(vu => vu.Uzmanlik!.Ad).OrderBy(ad => ad).ToList(),
                v.VeterinerHizmetleri
                    .OrderBy(vh => vh.Hizmet!.Ad)
                    .Select(vh => new HizmetOzetDto(vh.HizmetId, vh.Hizmet!.Ad, vh.Hizmet.SureDakika, vh.Hizmet.Ucret))
                    .ToList()))
            .ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id)
    {
        return _db.Veterinerler
            .Include(v => v.Klinik).ThenInclude(k => k!.CalismaSaatleri)
            .Include(v => v.Kullanici)
            .Include(v => v.VeterinerUzmanliklari).ThenInclude(vu => vu.Uzmanlik)
            .Include(v => v.VeterinerHizmetleri).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(Veteriner veteriner, string email, string parola,
        List<int> uzmanlikIdleri, List<int> hizmetIdleri)
    {
        var hata = await KontrolEtAsync(veteriner, uzmanlikIdleri, hizmetIdleri);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        email = email.Trim();
        if (await _kullanicilar.FindByEmailAsync(email) != null)
            return IslemSonucu.Basarisiz("Bu e-posta ile kayıtlı bir hesap zaten var.");

        await using var islem = await _db.Database.BeginTransactionAsync();

        // 1) Giriş hesabı (parola Identity tarafından hash'lenir) ve Veteriner rolü
        var hesap = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = veteriner.AdSoyad };
        var sonuc = await _kullanicilar.CreateAsync(hesap, parola);
        if (!sonuc.Succeeded)
            return IslemSonucu.Basarisiz(HataMetni(sonuc));
        await _kullanicilar.AddToRoleAsync(hesap, Roller.Veteriner);

        // 2) Veteriner kaydı, hesaba bağlanır; uzmanlıklar ve hizmetler ara tablolara yazılır
        veteriner.KullaniciId = hesap.Id;
        foreach (var uzmanlikId in uzmanlikIdleri.Distinct())
            veteriner.VeterinerUzmanliklari.Add(new VeterinerUzmanlik { UzmanlikId = uzmanlikId });
        foreach (var hizmetId in hizmetIdleri.Distinct())
            veteriner.VeterinerHizmetleri.Add(new VeterinerHizmet { HizmetId = hizmetId });

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam(veteriner.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(Veteriner veteriner, string email, string? yeniParola,
        List<int> uzmanlikIdleri, List<int> hizmetIdleri)
    {
        var mevcut = await _db.Veterinerler
            .Include(v => v.VeterinerUzmanliklari)
            .Include(v => v.VeterinerHizmetleri)
            .FirstOrDefaultAsync(v => v.Id == veteriner.Id);
        if (mevcut == null)
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");

        var hata = await KontrolEtAsync(veteriner, uzmanlikIdleri, hizmetIdleri);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        if (mevcut.KlinikId != veteriner.KlinikId)
        {
            // Randevuları eski klinikte kalırdı; müsaitlikleri de yeni kliniğin saatlerine uymayabilir.
            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == mevcut.Id))
                return IslemSonucu.Basarisiz("Randevusu olan veteriner başka kliniğe taşınamaz.");
            if (await _db.VeterinerMusaitlikleri.AnyAsync(m => m.VeterinerId == mevcut.Id))
                return IslemSonucu.Basarisiz("Kliniği değiştirmeden önce veterinerin müsaitlik saatlerini silin.");
        }

        email = email.Trim();
        var hesap = mevcut.KullaniciId == null ? null : await _kullanicilar.FindByIdAsync(mevcut.KullaniciId);

        // E-posta başka bir hesapta kullanılıyorsa değiştirilemez.
        var ayniEpostali = await _kullanicilar.FindByEmailAsync(email);
        if (ayniEpostali != null && ayniEpostali.Id != hesap?.Id)
            return IslemSonucu.Basarisiz("Bu e-posta ile kayıtlı başka bir hesap var.");

        await using var islem = await _db.Database.BeginTransactionAsync();

        if (hesap == null)
        {
            // Hesabı olmayan veterinere (ör. eski kayıt) parola girilirse hesap açılır.
            if (string.IsNullOrEmpty(yeniParola))
                return IslemSonucu.Basarisiz("Bu veterinerin giriş hesabı yok; hesap açmak için parola girin.");
            hesap = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = veteriner.AdSoyad };
            var acildi = await _kullanicilar.CreateAsync(hesap, yeniParola);
            if (!acildi.Succeeded)
                return IslemSonucu.Basarisiz(HataMetni(acildi));
            await _kullanicilar.AddToRoleAsync(hesap, Roller.Veteriner);
            mevcut.KullaniciId = hesap.Id;
        }
        else
        {
            hesap.Email = email;
            hesap.UserName = email;
            hesap.AdSoyad = veteriner.AdSoyad;
            var guncellendi = await _kullanicilar.UpdateAsync(hesap);
            if (!guncellendi.Succeeded)
                return IslemSonucu.Basarisiz(HataMetni(guncellendi));

            if (!string.IsNullOrEmpty(yeniParola))
            {
                // Parola sıfırlama için token sağlayıcı gerekmesin diye eski parola kaldırılıp yenisi eklenir.
                await _kullanicilar.RemovePasswordAsync(hesap);
                var parolaSonucu = await _kullanicilar.AddPasswordAsync(hesap, yeniParola);
                if (!parolaSonucu.Succeeded)
                    return IslemSonucu.Basarisiz(HataMetni(parolaSonucu));
            }
        }

        mevcut.KlinikId = veteriner.KlinikId;
        mevcut.AdSoyad = veteriner.AdSoyad;
        mevcut.Telefon = veteriner.Telefon;

        // Ara tablolar: seçimden çıkarılanlar silinir, yeni seçilenler eklenir.
        mevcut.VeterinerUzmanliklari.RemoveAll(vu => !uzmanlikIdleri.Contains(vu.UzmanlikId));
        foreach (var uzmanlikId in uzmanlikIdleri.Distinct().Where(id => mevcut.VeterinerUzmanliklari.All(vu => vu.UzmanlikId != id)))
            mevcut.VeterinerUzmanliklari.Add(new VeterinerUzmanlik { UzmanlikId = uzmanlikId });

        mevcut.VeterinerHizmetleri.RemoveAll(vh => !hizmetIdleri.Contains(vh.HizmetId));
        foreach (var hizmetId in hizmetIdleri.Distinct().Where(id => mevcut.VeterinerHizmetleri.All(vh => vh.HizmetId != id)))
            mevcut.VeterinerHizmetleri.Add(new VeterinerHizmet { HizmetId = hizmetId });

        await _db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam(mevcut.Id);
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner == null)
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");

        // Randevusu olan veteriner silinmez; silinseydi randevu geçmişi ve ciro raporu bozulurdu.
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return IslemSonucu.Basarisiz("Bu veterinere ait randevular var; veteriner silinemez.");

        // Hesabına kayıtlı hayvan varsa hesap silinemez (hayvanın sahibi o hesaptır).
        // Kontrol edilmeseydi veritabanı silmeyi reddeder ve kullanıcı hata sayfası görürdü.
        if (veteriner.KullaniciId != null && await _db.EvcilHayvanlar.AnyAsync(h => h.SahipId == veteriner.KullaniciId))
            return IslemSonucu.Basarisiz("Bu veterinerin hesabına kayıtlı hayvanlar var; veteriner silinemez.");

        await using var islem = await _db.Database.BeginTransactionAsync();

        // Uzmanlık, hizmet ve müsaitlik kayıtları veterinerle birlikte silinir (cascade).
        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();

        // Giriş hesabı da silinir; yoksa silinen veteriner Veteriner rolüyle giriş yapmaya devam ederdi.
        if (veteriner.KullaniciId != null)
        {
            var hesap = await _kullanicilar.FindByIdAsync(veteriner.KullaniciId);
            if (hesap != null)
            {
                // Hesap silinemezse veteriner de silinmez: transaction commit edilmeden çıkılır, geri alınır.
                var sonuc = await _kullanicilar.DeleteAsync(hesap);
                if (!sonuc.Succeeded)
                    return IslemSonucu.Basarisiz("Veterinerin giriş hesabı silinemedi; veteriner silinmedi.");
            }
        }

        await islem.CommitAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik)
    {
        if (musaitlik.Baslangic >= musaitlik.Bitis)
            return IslemSonucu.Basarisiz("Bitiş saati başlangıç saatinden sonra olmalıdır.");

        var veteriner = await _db.Veterinerler.FindAsync(musaitlik.VeterinerId);
        if (veteriner == null)
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");

        // Veteriner yalnızca klinik açıkken çalışabilir: aralık, kliniğin o günkü
        // çalışma saatlerinden birinin tamamen içinde olmalı.
        bool klinikAcik = await _db.CalismaSaatleri.AnyAsync(c =>
            c.KlinikId == veteriner.KlinikId &&
            c.Gun == musaitlik.Gun &&
            c.Baslangic <= musaitlik.Baslangic &&
            musaitlik.Bitis <= c.Bitis);
        if (!klinikAcik)
            return IslemSonucu.Basarisiz("Müsaitlik, kliniğin o günkü çalışma saatlerinin içinde olmalıdır.");

        // Aynı gün için çakışan iki aralık olmasın.
        bool cakisiyor = await _db.VeterinerMusaitlikleri.AnyAsync(m =>
            m.VeterinerId == musaitlik.VeterinerId &&
            m.Gun == musaitlik.Gun &&
            musaitlik.Baslangic < m.Bitis &&
            m.Baslangic < musaitlik.Bitis);
        if (cakisiyor)
            return IslemSonucu.Basarisiz("Bu gün için bu saatlerle çakışan bir müsaitlik zaten var.");

        _db.VeterinerMusaitlikleri.Add(musaitlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(musaitlik.Id);
    }

    public async Task<IslemSonucu> MusaitlikSilAsync(int id, int veterinerId)
    {
        // Müsaitlik, gelen veterinere ait olmalı; başka veterinerin kaydı bu sayfadan silinemez.
        var musaitlik = await _db.VeterinerMusaitlikleri.FirstOrDefaultAsync(m => m.Id == id && m.VeterinerId == veterinerId);
        if (musaitlik == null)
            return IslemSonucu.Basarisiz("Müsaitlik kaydı bulunamadı.");

        _db.VeterinerMusaitlikleri.Remove(musaitlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Ekleme ve güncellemede ortak kontroller. Sorun yoksa null döner.
    private async Task<string?> KontrolEtAsync(Veteriner veteriner, List<int> uzmanlikIdleri, List<int> hizmetIdleri)
    {
        veteriner.AdSoyad = veteriner.AdSoyad.Trim();
        veteriner.Telefon = veteriner.Telefon.Trim();

        if (!await _db.Klinikler.AnyAsync(k => k.Id == veteriner.KlinikId))
            return "Geçerli bir klinik seçin.";

        var istenenUzmanliklar = uzmanlikIdleri.Distinct().ToList();
        if (await _db.Uzmanliklar.CountAsync(u => istenenUzmanliklar.Contains(u.Id)) != istenenUzmanliklar.Count)
            return "Seçilen uzmanlıklardan biri bulunamadı.";

        // Veteriner yalnızca kendi kliniğinin hizmetlerini verebilir.
        var istenenHizmetler = hizmetIdleri.Distinct().ToList();
        if (await _db.Hizmetler.CountAsync(h => istenenHizmetler.Contains(h.Id) && h.KlinikId == veteriner.KlinikId) != istenenHizmetler.Count)
            return "Seçilen hizmetler veterinerin kliniğine ait olmalıdır.";

        return null;
    }

    // Identity hataları tek satır metne çevrilir.
    private static string HataMetni(IdentityResult sonuc) =>
        string.Join(" ", sonuc.Errors.Select(e => e.Description));
}
