using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class UzmanlikService : IUzmanlikService
{
    private readonly ApplicationDbContext _db;

    public UzmanlikService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<Uzmanlik>> ListeleAsync()
    {
        return _db.Uzmanliklar
            .Include(u => u.VeterinerUzmanliklari)
            .OrderBy(u => u.Ad)
            .ToListAsync();
    }

    public Task<Uzmanlik?> GetirAsync(int id)
    {
        return _db.Uzmanliklar
            .Include(u => u.VeterinerUzmanliklari)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(Uzmanlik uzmanlik)
    {
        var hata = await KontrolEtAsync(uzmanlik);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        _db.Uzmanliklar.Add(uzmanlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(uzmanlik.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(Uzmanlik uzmanlik)
    {
        var mevcut = await _db.Uzmanliklar.FindAsync(uzmanlik.Id);
        if (mevcut == null)
            return IslemSonucu.Basarisiz("Uzmanlık bulunamadı.");

        var hata = await KontrolEtAsync(uzmanlik);
        if (hata != null)
            return IslemSonucu.Basarisiz(hata);

        mevcut.Ad = uzmanlik.Ad;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(mevcut.Id);
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
        if (uzmanlik == null)
            return IslemSonucu.Basarisiz("Uzmanlık bulunamadı.");

        // Bir veterinere atanmış uzmanlık silinmez; silinseydi veterinerin bilgisinden sessizce düşerdi.
        if (await _db.VeterinerUzmanliklari.AnyAsync(vu => vu.UzmanlikId == id))
            return IslemSonucu.Basarisiz("Bu uzmanlık veterinerlere atanmış; önce veterinerlerden kaldırın.");

        _db.Uzmanliklar.Remove(uzmanlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Aynı adlı iki uzmanlık olmasın (güncellenen kaydın kendisi hariç). Sorun yoksa null döner.
    private async Task<string?> KontrolEtAsync(Uzmanlik uzmanlik)
    {
        uzmanlik.Ad = uzmanlik.Ad.Trim();

        var digerAdlar = await _db.Uzmanliklar
            .Where(u => u.Id != uzmanlik.Id)
            .Select(u => u.Ad)
            .ToListAsync();
        if (digerAdlar.Any(a => TurkceMetin.AyniMi(a, uzmanlik.Ad)))
            return "Bu adla bir uzmanlık zaten var.";

        return null;
    }
}
