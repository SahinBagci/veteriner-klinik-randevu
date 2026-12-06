using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class KlinikService : IKlinikService
{
    private readonly ApplicationDbContext _db;

    public KlinikService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Klinik>> ListeleAsync()
    {
        return _db.Klinikler
            .Include(k => k.Hizmetler)
            .OrderBy(k => k.Ad)
            .ToListAsync();
    }

    public Task<Klinik?> GetirAsync(int id)
    {
        return _db.Klinikler
            .Include(k => k.CalismaSaatleri)
            .FirstOrDefaultAsync(k => k.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(Klinik klinik)
    {
        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(klinik.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(Klinik klinik)
    {
        var mevcut = await _db.Klinikler.FindAsync(klinik.Id);
        if (mevcut == null)
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");

        // Yalnızca formdaki alanlar güncellenir.
        mevcut.Ad = klinik.Ad;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(mevcut.Id);
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik == null)
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");

        // Klinik silinince hizmetleri de silinir (cascade).
        // Hizmetlerden birinin randevusu varsa randevular bozulmasın diye silme engellenir.
        if (await _db.Randevular.AnyAsync(r => r.Hizmet!.KlinikId == id))
            return IslemSonucu.Basarisiz("Bu kliniğin hizmetlerine ait randevular var; klinik silinemez.");

        // Veterinerler cascade ile silinseydi giriş hesapları sahipsiz kalırdı.
        // Bu yüzden önce veterinerler (hesaplarıyla birlikte) Veterinerler sayfasından silinmeli.
        if (await _db.Veterinerler.AnyAsync(v => v.KlinikId == id))
            return IslemSonucu.Basarisiz("Bu kliniğe kayıtlı veterinerler var; önce veterinerleri silin.");

        _db.Klinikler.Remove(klinik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> CalismaSaatiEkleAsync(CalismaSaati saat)
    {
        if (saat.Baslangic >= saat.Bitis)
            return IslemSonucu.Basarisiz("Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!await _db.Klinikler.AnyAsync(k => k.Id == saat.KlinikId))
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");

        // Aynı gün için çakışan iki aralık olmasın.
        // İki aralık çakışır: yeni.Baslangic < mevcut.Bitis ve mevcut.Baslangic < yeni.Bitis
        bool cakisiyor = await _db.CalismaSaatleri.AnyAsync(c =>
            c.KlinikId == saat.KlinikId &&
            c.Gun == saat.Gun &&
            saat.Baslangic < c.Bitis &&
            c.Baslangic < saat.Bitis);
        if (cakisiyor)
            return IslemSonucu.Basarisiz("Bu gün için bu saatlerle çakışan bir çalışma saati zaten var.");

        _db.CalismaSaatleri.Add(saat);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(saat.Id);
    }

    public async Task<IslemSonucu> CalismaSaatiSilAsync(int id, int klinikId)
    {
        // Saat, gelen klinike ait olmalı; başka kliniğin saati bu sayfadan silinemez.
        var saat = await _db.CalismaSaatleri.FirstOrDefaultAsync(c => c.Id == id && c.KlinikId == klinikId);
        if (saat == null)
            return IslemSonucu.Basarisiz("Çalışma saati bulunamadı.");

        // Veterinerlerin müsaitliği kliniğin çalışma saatleri içinde olmalı.
        // Bu aralığa denk gelen bir müsaitlik varsa, saat silinince müsaitlik açıkta kalırdı.
        bool musaitlikVar = await _db.VeterinerMusaitlikleri.AnyAsync(m =>
            m.Veteriner!.KlinikId == klinikId &&
            m.Gun == saat.Gun &&
            m.Baslangic < saat.Bitis &&
            saat.Baslangic < m.Bitis);
        if (musaitlikVar)
            return IslemSonucu.Basarisiz("Bu saatlere denk gelen veteriner müsaitlikleri var; önce onları silin.");

        _db.CalismaSaatleri.Remove(saat);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }
}
