using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class HizmetService : IHizmetService
{
    private readonly ApplicationDbContext _db;

    public HizmetService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Hizmet>> ListeleAsync()
    {
        return _db.Hizmetler
            .Include(h => h.Klinik)
            .OrderBy(h => h.Klinik!.Ad)
            .ThenBy(h => h.Ad)
            .ToListAsync();
    }

    public Task<Hizmet?> GetirAsync(int id)
    {
        return _db.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<Hizmet?> AdlaGetirAsync(string ad)
    {
        // Türkçe büyük/küçük harf farkı gözetilmez ("AŞI" = "aşı", "IŞIK" = "ışık"); SQLite bunu bilmediği için
        // karşılaştırma bellekte yapılır (hizmet sayısı az).
        var turkce = new System.Globalization.CultureInfo("tr-TR");
        var aranan = (ad ?? string.Empty).Trim().ToLower(turkce);
        if (aranan.Length == 0)
            return null;

        var hizmetler = await _db.Hizmetler.ToListAsync();
        var tam = hizmetler.FirstOrDefault(h => h.Ad.ToLower(turkce) == aranan);
        if (tam != null)
            return tam;

        // Tam eşleşme yoksa adın içinde geçen tek hizmet kabul edilir ("kısır" -> "Kısırlaştırma").
        // Birden fazla hizmet eşleşirse hangisinin istendiği belli olmadığı için null döner.
        var icinde = hizmetler.Where(h => h.Ad.ToLower(turkce).Contains(aranan)).ToList();
        return icinde.Count == 1 ? icinde[0] : null;
    }

    public async Task<IslemSonucu> EkleAsync(Hizmet hizmet)
    {
        var hata = await KontrolEtAsync(hizmet);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(hizmet.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(Hizmet hizmet)
    {
        var mevcut = await _db.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut == null)
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        var hata = await KontrolEtAsync(hizmet);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        // Randevusu olan hizmet başka kliniğe taşınmaz; taşınsaydı randevudaki veteriner
        // bir klinikte, hizmet başka klinikte kalırdı.
        if (mevcut.KlinikId != hizmet.KlinikId && await _db.Randevular.AnyAsync(r => r.HizmetId == mevcut.Id))
            return IslemSonucu.Basarisiz("Bu hizmete ait randevular var; hizmet başka kliniğe taşınamaz.");

        // Veteriner yalnızca kendi kliniğinin hizmetlerini verebilir; taşınırsa bu kural bozulurdu.
        if (mevcut.KlinikId != hizmet.KlinikId && await _db.VeterinerHizmetleri.AnyAsync(vh => vh.HizmetId == mevcut.Id))
            return IslemSonucu.Basarisiz("Bu hizmeti veren veterinerler var; hizmet başka kliniğe taşınamaz.");

        // Fiyat veya süre değişse bile eski randevular etkilenmez:
        // randevu, oluşturulduğu andaki süre ve ücreti kendi üzerinde saklar.
        mevcut.KlinikId = hizmet.KlinikId;
        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(mevcut.Id);
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        // Randevusu olan hizmet silinmez; silinseydi ciro raporu ve eski randevular bozulurdu.
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
            return IslemSonucu.Basarisiz("Bu hizmete ait randevular var; hizmet silinemez.");

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Ekleme ve güncellemede ortak kontroller. Sorun yoksa null döner.
    private async Task<string?> KontrolEtAsync(Hizmet hizmet)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
            return "Geçerli bir klinik seçin.";

        // Aynı klinikte aynı adlı iki hizmet olmasın (güncellenen kaydın kendisi hariç).
        // Büyük/küçük harf fark etmez: "Aşı", "aşı" ve "AŞI" aynı sayılır (TurkceMetin).
        string ad = hizmet.Ad.Trim();
        var digerAdlar = await _db.Hizmetler
            .Where(h => h.KlinikId == hizmet.KlinikId && h.Id != hizmet.Id)
            .Select(h => h.Ad)
            .ToListAsync();
        if (digerAdlar.Any(a => TurkceMetin.AyniMi(a, ad)))
            return "Bu klinikte aynı adlı bir hizmet zaten var.";

        hizmet.Ad = ad;
        return null;
    }
}
