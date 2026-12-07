using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class KullaniciService : IKullaniciService
{
    private static readonly string[] GecerliRoller = { Roller.Admin, Roller.Veteriner, Roller.Uye };

    private readonly ApplicationDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public KullaniciService(ApplicationDbContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    public async Task<List<KullaniciListeDto>> ListeleAsync(string? rol)
    {
        // Bilinmeyen bir rol adı gelirse filtre uygulanmaz.
        List<Kullanici> kullanicilar = GecerliRoller.Contains(rol)
            ? (await _kullanicilar.GetUsersInRoleAsync(rol!)).ToList()
            : await _db.Users.ToListAsync();

        // Her sahibin hayvan sayısı tek sorguda: SahipId'ye göre gruplanıp sayılır.
        var hayvanSayilari = await _db.EvcilHayvanlar
            .GroupBy(h => h.SahipId)
            .Select(g => new { SahipId = g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.SahipId, x => x.Sayi);

        var liste = new List<KullaniciListeDto>();
        foreach (var kullanici in kullanicilar.OrderBy(k => k.AdSoyad))
        {
            var roller = await _kullanicilar.GetRolesAsync(kullanici);
            liste.Add(new KullaniciListeDto(
                kullanici.Id,
                kullanici.AdSoyad,
                kullanici.Email ?? string.Empty,
                roller.ToList(),
                hayvanSayilari.GetValueOrDefault(kullanici.Id),
                kullanici.McpAnahtari != null));
        }
        return liste;
    }

    public async Task<ProfilDto?> ProfilGetirAsync(string kullaniciId)
    {
        var kullanici = await _kullanicilar.FindByIdAsync(kullaniciId);
        if (kullanici == null)
            return null;

        var roller = await _kullanicilar.GetRolesAsync(kullanici);
        return new ProfilDto(kullanici.AdSoyad, kullanici.Email ?? string.Empty, roller.ToList(), kullanici.McpAnahtari);
    }

    public async Task<IslemSonucu> McpAnahtariUretAsync(string kullaniciId)
    {
        var kullanici = await _kullanicilar.FindByIdAsync(kullaniciId);
        if (kullanici == null)
            return IslemSonucu.Basarisiz("Kullanıcı bulunamadı.");

        // 32 rastgele bayt -> 64 karakterlik onaltılık metin.
        // RandomNumberGenerator kriptografik olarak güvenlidir; Random veya Guid gibi tahmin edilemez.
        // Yeni anahtar eskisinin yerine yazılır, eski anahtarla gelen istekler artık 401 alır.
        kullanici.McpAnahtari = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        var sonuc = await _kullanicilar.UpdateAsync(kullanici);
        return sonuc.Succeeded
            ? IslemSonucu.Tamam()
            : IslemSonucu.Basarisiz("Anahtar oluşturulamadı, tekrar deneyin.");
    }

    public async Task<IslemSonucu> McpAnahtariSilAsync(string kullaniciId)
    {
        var kullanici = await _kullanicilar.FindByIdAsync(kullaniciId);
        if (kullanici == null)
            return IslemSonucu.Basarisiz("Kullanıcı bulunamadı.");

        // Anahtar silinince API ve MCP'ye bu hesapla Bearer erişimi kapanır.
        kullanici.McpAnahtari = null;
        await _kullanicilar.UpdateAsync(kullanici);
        return IslemSonucu.Tamam();
    }
}
