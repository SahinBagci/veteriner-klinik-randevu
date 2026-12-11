using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class RandevuService : IRandevuService
{
    // Uygun saatler bu aralıkla listelenir: 09:00, 09:30, 10:00 ...
    private const int SaatAdimiDakika = 30;

    // En fazla bu kadar gün sonrasına randevu alınabilir. API de tarihi bu sınırla kontrol eder.
    public const int EnUzakGun = 90;

    // Hekimin ve hayvanın takvimini dolduran durumlar. Reddedilen, iptal edilen ve
    // tamamlanan randevular saati boşaltır.
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // Aynı anda gelen iki istek aynı boş saati görüp ikisi de kaydedilmesin diye
    // kontrol ve kayıt tek seferde bir istek tarafından yapılır.
    private static readonly SemaphoreSlim KayitKilidi = new(1, 1);

    private readonly ApplicationDbContext _db;

    public RandevuService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IslemSonucu> OlusturAsync(RandevuOlusturDto istek, string kullaniciId)
    {
        var baslangic = DakikayaYuvarla(istek.Baslangic);

        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == kullaniciId);
        if (hayvan == null)
            return IslemSonucu.Basarisiz("Hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(istek.HizmetId);
        if (hizmet == null)
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        var veteriner = await _db.Veterinerler.FindAsync(istek.VeterinerId);
        if (veteriner == null)
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        await KayitKilidi.WaitAsync();
        try
        {
            var hata = await KurallariKontrolEtAsync(hayvan, hizmet, veteriner, baslangic, bitis, haricRandevuId: null);
            if (hata != null)
                return IslemSonucu.Basarisiz(hata);

            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                HizmetId = hizmet.Id,
                VeterinerId = veteriner.Id,
                Baslangic = baslangic,
                Bitis = bitis,
                // Süre ve ücret hizmetten kopyalanır; hizmet sonradan değişse de randevu bozulmaz.
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };
            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            return IslemSonucu.Tamam(randevu.Id);
        }
        finally
        {
            KayitKilidi.Release();
        }
    }

    public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var sonuc = new List<UygunSaatDto>();

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return sonuc;

        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (tarih < bugun || tarih > bugun.AddDays(EnUzakGun))
            return sonuc;

        var veterinerler = await _db.Veterinerler
            .Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        foreach (var veteriner in veterinerler)
        {
            var takvim = await TakvimGetirAsync(veteriner, tarih);

            foreach (var musaitlik in takvim.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                var aralikBasi = tarih.ToDateTime(musaitlik.Baslangic);
                var aralikSonu = tarih.ToDateTime(musaitlik.Bitis);

                // İlk aday saat, aralığın başından sonraki ilk tam ya da buçuk saattir (09:10 -> 09:30).
                var aday = aralikBasi.Date.AddMinutes(
                    Math.Ceiling(aralikBasi.TimeOfDay.TotalMinutes / SaatAdimiDakika) * SaatAdimiDakika);

                for (; aday.AddMinutes(hizmet.SureDakika) <= aralikSonu; aday = aday.AddMinutes(SaatAdimiDakika))
                {
                    if (aday <= DateTime.Now)
                        continue;

                    var adayBitis = aday.AddMinutes(hizmet.SureDakika);
                    if (UygunlukHatasi(aday, adayBitis, takvim) == null)
                        sonuc.Add(new UygunSaatDto(veteriner.Id, veteriner.AdSoyad, aday, adayBitis));
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    public async Task<List<UygunVeterinerDto>> UygunVeterinerleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        // Boş saatler aynı kurallarla bulunur, sonra LINQ ile hekime göre gruplanır.
        // Boş saati olmayan hekim listede yer almaz.
        var saatler = await UygunSaatleriGetirAsync(hizmetId, tarih);
        var hekimIdleri = saatler.Select(s => s.VeterinerId).Distinct().ToList();

        // Önce Select: klinik adı SQL'de okunur. (ToDictionaryAsync'in seçicileri bellekte çalışır;
        // Select olmadan Klinik yüklenmediği için null kalır.)
        var klinikAdlari = await _db.Veterinerler
            .Where(v => hekimIdleri.Contains(v.Id))
            .Select(v => new { v.Id, KlinikAdi = v.Klinik!.Ad })
            .ToDictionaryAsync(v => v.Id, v => v.KlinikAdi);

        return saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .OrderBy(g => g.Key.VeterinerAdi)
            .Select(g => new UygunVeterinerDto(
                g.Key.VeterinerId,
                g.Key.VeterinerAdi,
                klinikAdlari[g.Key.VeterinerId],
                g.OrderBy(s => s.Baslangic).Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();
    }

    public Task<List<RandevuDto>> KullaniciRandevulariAsync(string kullaniciId)
    {
        return DtoyaCevir(_db.Randevular.Where(r => r.EvcilHayvan!.SahipId == kullaniciId));
    }

    public Task<List<RandevuDto>> VeterinerRandevulariAsync(string veterinerKullaniciId)
    {
        return DtoyaCevir(_db.Randevular.Where(r => r.Veteriner!.KullaniciId == veterinerKullaniciId));
    }

    public Task<List<RandevuDto>> TumuAsync()
    {
        return DtoyaCevir(_db.Randevular);
    }

    public async Task<RandevuDto?> GetirAsync(int id, string kullaniciId)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return null;

        bool gorebilir = randevu.EvcilHayvan!.SahipId == kullaniciId
            || randevu.Veteriner!.KullaniciId == kullaniciId
            || await AdminMiAsync(kullaniciId);
        if (!gorebilir)
            return null;

        var liste = await DtoyaCevir(_db.Randevular.Where(r => r.Id == id));
        return liste.FirstOrDefault();
    }

    public async Task<IslemSonucu> OnaylaAsync(int id, string kullaniciId)
    {
        var randevu = await YonetilebilirRandevuAsync(id, kullaniciId);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Basarisiz("Yalnızca onay bekleyen randevular onaylanabilir.");

        if (randevu.Baslangic <= DateTime.Now)
            return IslemSonucu.Basarisiz("Saati geçmiş randevu onaylanamaz.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu.Id);
    }

    public async Task<IslemSonucu> ReddetAsync(int id, string kullaniciId, string? neden)
    {
        var randevu = await YonetilebilirRandevuAsync(id, kullaniciId);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Basarisiz("Yalnızca onay bekleyen randevular reddedilebilir.");

        neden = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim();
        if (neden != null && neden.Length > 500)
            return IslemSonucu.Basarisiz("Red nedeni en fazla 500 karakter olabilir.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = neden;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu.Id);
    }

    public async Task<IslemSonucu> IptalEtAsync(int id, string kullaniciId)
    {
        var randevu = await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (!AktifDurumlar.Contains(randevu.Durum))
            return IslemSonucu.Basarisiz("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");

        if (randevu.Baslangic <= DateTime.Now)
            return IslemSonucu.Basarisiz("Saati geçmiş randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu.Id);
    }

    public async Task<IslemSonucu> TamamlaAsync(int id, string kullaniciId)
    {
        var randevu = await YonetilebilirRandevuAsync(id, kullaniciId);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return IslemSonucu.Basarisiz("Yalnızca onaylanmış randevular tamamlanabilir.");

        // Saat kontrolü bilerek yapılmaz: geçmişe randevu alınamadığı için, olsaydı
        // randevu -> onay -> tamamla -> muayene notu akışı aynı gün gösterilemezdi.
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, RandevuOlusturDto istek, string kullaniciId)
    {
        // Hayvan Admin'in olmadığı için sahiplik yerine Admin rolü kontrol edilir.
        if (!await AdminMiAsync(kullaniciId))
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        if (!AktifDurumlar.Contains(randevu.Durum))
            return IslemSonucu.Basarisiz("Yalnızca bekleyen veya onaylanmış randevular düzenlenebilir.");

        var hayvan = await _db.EvcilHayvanlar.FindAsync(istek.EvcilHayvanId);
        if (hayvan == null)
            return IslemSonucu.Basarisiz("Hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(istek.HizmetId);
        if (hizmet == null)
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        var veteriner = await _db.Veterinerler.FindAsync(istek.VeterinerId);
        if (veteriner == null)
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");

        // Hizmet değişmediyse randevunun kayıttaki süresi ve ücreti korunur;
        // değiştiyse yeni hizmetin süresi ve ücreti alınır.
        bool hizmetDegisti = hizmet.Id != randevu.HizmetId;
        int sure = hizmetDegisti ? hizmet.SureDakika : randevu.SureDakika;
        var baslangic = DakikayaYuvarla(istek.Baslangic);
        var bitis = baslangic.AddMinutes(sure);

        await KayitKilidi.WaitAsync();
        try
        {
            // Oluşturmadaki kurallar aynen uygulanır; çakışma hesabında randevunun kendisi sayılmaz.
            var hata = await KurallariKontrolEtAsync(hayvan, hizmet, veteriner, baslangic, bitis, haricRandevuId: randevu.Id);
            if (hata != null)
                return IslemSonucu.Basarisiz(hata);

            randevu.EvcilHayvanId = hayvan.Id;
            randevu.HizmetId = hizmet.Id;
            randevu.VeterinerId = veteriner.Id;
            randevu.Baslangic = baslangic;
            randevu.Bitis = bitis;
            randevu.SureDakika = sure;
            if (hizmetDegisti)
                randevu.Ucret = hizmet.Ucret;
            await _db.SaveChangesAsync();
            return IslemSonucu.Tamam(randevu.Id);
        }
        finally
        {
            KayitKilidi.Release();
        }
    }

    public async Task<IslemSonucu> SilAsync(int id, string kullaniciId)
    {
        if (!await AdminMiAsync(kullaniciId))
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        // Muayene notu varsa o da silinir (veritabanında Cascade tanımlı).
        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Ekranda gösterilecek Türkçe durum adı.
    public static string DurumAdi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Onay bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal edildi",
        _ => durum.ToString()
    };

    // Hekimin bir gündeki müsaitlikleri, kliniğinin o günkü çalışma saatleri ve aktif randevuları.
    private record GunlukTakvim(List<VeterinerMusaitlik> Musaitlikler, List<CalismaSaati> CalismaSaatleri, List<Randevu> Randevular);

    // Saniye ve salise atılır; randevular dakika hassasiyetindedir.
    private static DateTime DakikayaYuvarla(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);

    // Oluşturma ve Admin düzenlemesinde ortak kurallar. Sorun yoksa null.
    // haricRandevuId: düzenlenen randevu; çakışma hesabında kendisiyle karşılaştırılmaz.
    private async Task<string?> KurallariKontrolEtAsync(EvcilHayvan hayvan, Hizmet hizmet, Veteriner veteriner,
        DateTime baslangic, DateTime bitis, int? haricRandevuId)
    {
        bool hizmetiVeriyor = await _db.VeterinerHizmetleri
            .AnyAsync(vh => vh.VeterinerId == veteriner.Id && vh.HizmetId == hizmet.Id);
        if (!hizmetiVeriyor)
            return "Seçilen veteriner bu hizmeti vermiyor.";

        if (baslangic <= DateTime.Now)
            return "Geçmiş bir saate randevu alınamaz.";

        // Uygun saatler listesiyle aynı dilimler: 09:00, 09:30, 10:00 ...
        if (baslangic.Minute % SaatAdimiDakika != 0)
            return "Randevular yarım saatlik dilimlerle alınır (ör. 10:00, 10:30).";

        if (baslangic.Date > DateTime.Today.AddDays(EnUzakGun))
            return $"En fazla {EnUzakGun} gün sonrasına randevu alınabilir.";

        var takvim = await TakvimGetirAsync(veteriner, DateOnly.FromDateTime(baslangic), haricRandevuId);
        var hata = UygunlukHatasi(baslangic, bitis, takvim);
        if (hata != null)
            return hata;

        bool hayvanMesgul = await _db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == hayvan.Id && r.Id != haricRandevuId && AktifDurumlar.Contains(r.Durum) &&
            r.Baslangic < bitis && baslangic < r.Bitis);
        if (hayvanMesgul)
            return $"{hayvan.Ad} için bu saatlerle çakışan başka bir randevu var.";

        return null;
    }

    private async Task<GunlukTakvim> TakvimGetirAsync(Veteriner veteriner, DateOnly tarih, int? haricRandevuId = null)
    {
        var gun = tarih.DayOfWeek;
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        var musaitlikler = await _db.VeterinerMusaitlikleri
            .Where(m => m.VeterinerId == veteriner.Id && m.Gun == gun)
            .ToListAsync();

        var calismaSaatleri = await _db.CalismaSaatleri
            .Where(c => c.KlinikId == veteriner.KlinikId && c.Gun == gun)
            .ToListAsync();

        var randevular = await _db.Randevular
            .Where(r => r.VeterinerId == veteriner.Id && r.Id != haricRandevuId && AktifDurumlar.Contains(r.Durum) &&
                        r.Baslangic < gunSonu && gunBasi < r.Bitis)
            .ToListAsync();

        return new GunlukTakvim(musaitlikler, calismaSaatleri, randevular);
    }

    // Randevu oluştururken ve uygun saatleri listelerken aynı kurallar kullanılır. Sorun yoksa null.
    private static string? UygunlukHatasi(DateTime baslangic, DateTime bitis, GunlukTakvim takvim)
    {
        // Randevu gece yarısını geçemez; müsaitlik ve çalışma saatleri gün içindedir.
        if (bitis.Date != baslangic.Date && bitis != baslangic.Date.AddDays(1))
            return "Randevu aynı gün içinde bitmelidir.";

        var bas = TimeOnly.FromDateTime(baslangic);
        // 24:00'te biten aralık TimeOnly ile yazılamaz; bu durumda gün sonu kabul edilir.
        var bit = bitis.Date != baslangic.Date ? TimeOnly.MaxValue : TimeOnly.FromDateTime(bitis);

        if (!takvim.Musaitlikler.Any(m => m.Baslangic <= bas && bit <= m.Bitis))
            return "Veteriner bu saatlerde müsait değil.";

        if (!takvim.CalismaSaatleri.Any(c => c.Baslangic <= bas && bit <= c.Bitis))
            return "Klinik bu saatlerde açık değil.";

        if (takvim.Randevular.Any(r => r.Baslangic < bitis && baslangic < r.Bitis))
            return "Veterinerin bu saatlerle çakışan başka bir randevusu var.";

        return null;
    }

    // Onaylama, reddetme ve tamamlama: Admin her randevuyu, veteriner yalnızca kendi randevusunu yönetir.
    private async Task<Randevu?> YonetilebilirRandevuAsync(int id, string kullaniciId)
    {
        if (await AdminMiAsync(kullaniciId))
            return await _db.Randevular.FindAsync(id);

        return await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == kullaniciId);
    }

    private Task<bool> AdminMiAsync(string kullaniciId)
    {
        return (from ur in _db.UserRoles
                join rol in _db.Roles on ur.RoleId equals rol.Id
                where ur.UserId == kullaniciId && rol.Name == Roller.Admin
                select ur).AnyAsync();
    }

    private static async Task<List<RandevuDto>> DtoyaCevir(IQueryable<Randevu> sorgu)
    {
        var liste = await sorgu
            .OrderByDescending(r => r.Baslangic)
            .Select(r => new
            {
                r.Id,
                r.EvcilHayvanId,
                HayvanAdi = r.EvcilHayvan!.Ad,
                SahipAdi = r.EvcilHayvan.Sahip!.AdSoyad,
                r.HizmetId,
                HizmetAdi = r.Hizmet!.Ad,
                r.VeterinerId,
                VeterinerAdi = r.Veteriner!.AdSoyad,
                r.Baslangic,
                r.Bitis,
                r.SureDakika,
                r.Ucret,
                r.Durum,
                r.RedNedeni,
                MuayeneNotuVar = r.MuayeneNotu != null,
                r.OlusturmaTarihi
            })
            .ToListAsync();

        return liste.Select(r => new RandevuDto(r.Id, r.EvcilHayvanId, r.HayvanAdi, r.SahipAdi,
                r.HizmetId, r.HizmetAdi, r.VeterinerId, r.VeterinerAdi, r.Baslangic, r.Bitis,
                r.SureDakika, r.Ucret, r.Durum, DurumAdi(r.Durum), r.RedNedeni, r.MuayeneNotuVar,
                r.OlusturmaTarihi))
            .ToList();
    }
}
