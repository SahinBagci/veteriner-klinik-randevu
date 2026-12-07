using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class AsiService : IAsiService
{
    // Aşı adlarını gruplarken "Kuduz" ve "KUDUZ" aynı aşı sayılır (Türkçe, büyük/küçük harf duyarsız).
    private static readonly StringComparer AsiAdiKarsilastirici = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

    private readonly ApplicationDbContext _db;

    public AsiService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AsiTakvimiDto?> TakvimGetirAsync(int evcilHayvanId, string kullaniciId)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId);
        if (hayvan == null)
            return null;

        var bugun = DateOnly.FromDateTime(DateTime.Now);

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
            .ToList();

        // Aynı aşının birden fazla kaydı olabilir (ör. her yıl kuduz). Sonraki doz olarak yalnızca
        // en son kayıttaki tarih geçerlidir; eski kayıtlardaki tarih yeni dozla zaten karşılanmıştır.
        var yaklasan = hayvan.AsiKayitlari
            .GroupBy(a => a.AsiAdi, AsiAdiKarsilastirici)
            .Select(grup => grup.OrderByDescending(a => a.YapildigiTarih).First())
            .Where(a => a.SonrakiDozTarihi != null)
            .Select(a => new YaklasanAsiDto(a.AsiAdi, a.SonrakiDozTarihi!.Value, a.SonrakiDozTarihi < bugun))
            .OrderBy(y => y.Tarih)
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }

    public Task<AsiKaydi?> GetirAsync(int id, string kullaniciId)
    {
        // Kayıt, hayvanının sahibine göre aranır: başkasının hayvanına ait kayıt id'si yazılırsa null döner.
        return _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == kullaniciId);
    }

    public async Task<IslemSonucu> EkleAsync(AsiKaydi kayit, string kullaniciId)
    {
        // Hayvan id'si formdan gelir; kullanıcıya ait olduğu burada kontrol edilir.
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == kayit.EvcilHayvanId && h.SahipId == kullaniciId);
        if (hayvan == null)
            return IslemSonucu.Basarisiz("Hayvan bulunamadı.");

        var hata = KontrolEt(kayit, hayvan.DogumTarihi);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        _db.AsiKayitlari.Add(kayit);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(kayit.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(AsiKaydi kayit, string kullaniciId)
    {
        var mevcut = await GetirAsync(kayit.Id, kullaniciId);
        if (mevcut == null)
            return IslemSonucu.Basarisiz("Aşı kaydı bulunamadı.");

        var hata = KontrolEt(kayit, mevcut.EvcilHayvan!.DogumTarihi);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        // Kayıt başka bir hayvana taşınmaz; EvcilHayvanId değişmez.
        mevcut.AsiAdi = kayit.AsiAdi;
        mevcut.YapildigiTarih = kayit.YapildigiTarih;
        mevcut.SonrakiDozTarihi = kayit.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(mevcut.Id);
    }

    public async Task<IslemSonucu> SilAsync(int id, string kullaniciId)
    {
        var kayit = await GetirAsync(id, kullaniciId);
        if (kayit == null)
            return IslemSonucu.Basarisiz("Aşı kaydı bulunamadı.");

        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Ekleme ve güncellemede ortak kontroller. Sorun yoksa null döner.
    private static string? KontrolEt(AsiKaydi kayit, DateOnly dogumTarihi)
    {
        kayit.AsiAdi = kayit.AsiAdi.Trim();

        if (kayit.YapildigiTarih > DateOnly.FromDateTime(DateTime.Now))
            return "Yapıldığı tarih bugünden sonra olamaz; yalnızca yapılmış aşılar kaydedilir.";

        if (kayit.YapildigiTarih < dogumTarihi)
            return $"Yapıldığı tarih, hayvanın doğum tarihinden ({dogumTarihi:dd.MM.yyyy}) önce olamaz.";

        if (kayit.SonrakiDozTarihi != null && kayit.SonrakiDozTarihi <= kayit.YapildigiTarih)
            return "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.";

        return null;
    }
}
