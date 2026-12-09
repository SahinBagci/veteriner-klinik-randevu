using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class MuayeneNotuService : IMuayeneNotuService
{
    private const int EnFazlaUzunluk = 2000;

    private readonly ApplicationDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public MuayeneNotuService(ApplicationDbContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    public async Task<MuayeneNotuDto?> GetirAsync(int randevuId, string kullaniciId)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu?.MuayeneNotu == null)
            return null;

        // Notu hayvanın sahibi, randevunun veterineri ve Admin görebilir.
        bool gorebilir = randevu.EvcilHayvan!.SahipId == kullaniciId
            || randevu.Veteriner!.KullaniciId == kullaniciId
            || await AdminMiAsync(kullaniciId);
        if (!gorebilir)
            return null;

        var not = randevu.MuayeneNotu;
        return new MuayeneNotuDto(not.Id, not.RandevuId, not.Notlar, not.OlusturmaTarihi);
    }

    public async Task<IslemSonucu> KaydetAsync(int randevuId, string notlar, string kullaniciId)
    {
        var randevu = await VeterinerinRandevusuAsync(randevuId, kullaniciId);
        if (randevu == null)
            return IslemSonucu.Basarisiz("Randevu bulunamadı.");

        // Not yalnızca muayenesi yapılmış (tamamlanmış) randevuya yazılır.
        if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu.Basarisiz("Muayene notu yalnızca tamamlanmış randevuya yazılabilir.");

        notlar = (notlar ?? string.Empty).Trim();
        if (notlar.Length == 0)
            return IslemSonucu.Basarisiz("Not boş olamaz.");
        if (notlar.Length > EnFazlaUzunluk)
            return IslemSonucu.Basarisiz($"Not en fazla {EnFazlaUzunluk} karakter olabilir.");

        // Randevunun tek notu olur: varsa güncellenir, yoksa eklenir.
        if (randevu.MuayeneNotu == null)
        {
            randevu.MuayeneNotu = new MuayeneNotu
            {
                RandevuId = randevu.Id,
                Notlar = notlar,
                OlusturmaTarihi = DateTime.Now
            };
        }
        else
        {
            randevu.MuayeneNotu.Notlar = notlar;
        }

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam(randevu.MuayeneNotu.Id);
    }

    public async Task<IslemSonucu> SilAsync(int randevuId, string kullaniciId)
    {
        var randevu = await VeterinerinRandevusuAsync(randevuId, kullaniciId);
        if (randevu?.MuayeneNotu == null)
            return IslemSonucu.Basarisiz("Muayene notu bulunamadı.");

        _db.MuayeneNotlari.Remove(randevu.MuayeneNotu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Notu yazma ve silme yetkisi yalnızca randevunun veterinerinde; başkasının randevusuysa null.
    private Task<Randevu?> VeterinerinRandevusuAsync(int randevuId, string kullaniciId)
    {
        return _db.Randevular
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.Veteriner!.KullaniciId == kullaniciId);
    }

    private async Task<bool> AdminMiAsync(string kullaniciId)
    {
        var kullanici = await _kullanicilar.FindByIdAsync(kullaniciId);
        return kullanici != null && await _kullanicilar.IsInRoleAsync(kullanici, Roller.Admin);
    }
}
