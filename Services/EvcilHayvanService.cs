using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class EvcilHayvanService : IEvcilHayvanService
{
    // Doğum tarihi en fazla bu kadar yıl önce olabilir (formdaki tarih seçici de aynı sınırı kullanır).
    public const int EnFazlaYas = 50;

    private readonly ApplicationDbContext _db;

    public EvcilHayvanService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<EvcilHayvanDto>> KullaniciHayvanlariAsync(string kullaniciId)
    {
        // Yalnızca giriş yapan kullanıcının hayvanları; Select ile entity DTO'ya çevrilir.
        return _db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo))
            .ToListAsync();
    }

    public Task<EvcilHayvan?> GetirAsync(int id, string kullaniciId)
    {
        // Id ile birlikte SahipId de aranır: adres çubuğunda başkasının hayvan id'si yazılırsa null döner.
        return _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);
    }

    public async Task<EvcilHayvan?> AdlaGetirAsync(string ad, string kullaniciId)
    {
        // SQLite Türkçe harfleri (İ, ı, Ş...) doğru küçültemediği için karşılaştırma
        // kullanıcının hayvanları belleğe alındıktan sonra C# tarafında yapılır.
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .ToListAsync();
        return hayvanlar.FirstOrDefault(h => TurkceMetin.AyniMi(h.Ad, ad));
    }

    public async Task<IslemSonucu> EkleAsync(EvcilHayvan hayvan, string kullaniciId)
    {
        // Sahip formdan değil, giriş yapan kullanıcıdan alınır.
        hayvan.SahipId = kullaniciId;

        var hata = await KontrolEtAsync(hayvan);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(hayvan.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(EvcilHayvan hayvan, string kullaniciId)
    {
        var mevcut = await GetirAsync(hayvan.Id, kullaniciId);
        if (mevcut == null)
            return IslemSonucu.Basarisiz("Hayvan bulunamadı.");

        hayvan.SahipId = kullaniciId;
        var hata = await KontrolEtAsync(hayvan);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        // Yalnızca formdaki alanlar güncellenir; SahipId değişmez.
        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(mevcut.Id);
    }

    public async Task<IslemSonucu> SilAsync(int id, string kullaniciId)
    {
        var hayvan = await GetirAsync(id, kullaniciId);
        if (hayvan == null)
            return IslemSonucu.Basarisiz("Hayvan bulunamadı.");

        // Randevusu olan hayvan silinmez (Randevu -> EvcilHayvan ilişkisi Restrict).
        // Aşı kayıtları hayvanla birlikte silinir (Cascade).
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return IslemSonucu.Basarisiz("Bu hayvana ait randevular var; hayvan silinemez.");

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Ekleme ve güncellemede ortak kontroller. Sorun yoksa null döner.
    private async Task<string?> KontrolEtAsync(EvcilHayvan hayvan)
    {
        hayvan.Ad = hayvan.Ad.Trim();
        hayvan.Tur = hayvan.Tur.Trim();
        hayvan.Irk = string.IsNullOrWhiteSpace(hayvan.Irk) ? null : hayvan.Irk.Trim();

        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (hayvan.DogumTarihi > bugun)
            return "Doğum tarihi bugünden sonra olamaz.";

        // Alt sınır: 50 yıldan eski doğum tarihi gerçekçi değil (ör. yanlışlıkla 1800 yazılması).
        if (hayvan.DogumTarihi < bugun.AddYears(-EnFazlaYas))
            return "Doğum tarihi geçerli değil.";

        // Bir üyenin aynı adlı iki hayvanı olamaz (MCP hayvanı adıyla bulur).
        // Güncellenen kaydın kendisi hariç tutulur.
        var digerAdlar = await _db.EvcilHayvanlar
            .Where(h => h.SahipId == hayvan.SahipId && h.Id != hayvan.Id)
            .Select(h => h.Ad)
            .ToListAsync();
        if (digerAdlar.Any(a => TurkceMetin.AyniMi(a, hayvan.Ad)))
            return "Bu adla kayıtlı bir hayvanınız zaten var.";

        return null;
    }
}
