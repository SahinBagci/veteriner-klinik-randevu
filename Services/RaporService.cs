using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class RaporService : IRaporService
{
    private readonly ApplicationDbContext _db;

    public RaporService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<HizmetCiroRaporuDto> HizmetCiroAsync(DateOnly baslangic, DateOnly bitis)
    {
        var ilk = baslangic.ToDateTime(TimeOnly.MinValue);
        var sonGununErtesi = bitis.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // Tarih ve durum filtresi veritabanında (LINQ -> SQL) yapılır.
        // SQLite decimal toplayamadığı için Sum, satırlar belleğe alındıktan sonra hesaplanır.
        var randevular = await _db.Randevular
            .Where(r => r.Baslangic >= ilk && r.Baslangic < sonGununErtesi
                && r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
            .Select(r => new { r.HizmetId, r.Durum, r.Ucret })
            .ToListAsync();

        var hizmetler = await _db.Hizmetler
            .Select(h => new { h.Id, h.Ad })
            .ToListAsync();

        // Her hizmet listelenir (randevusu yoksa 0); en çok ciro yapan üstte, eşitlikte ada göre.
        var satirlar = hizmetler
            .GroupJoin(randevular, h => h.Id, r => r.HizmetId, (h, hRandevular) =>
            {
                var tamamlanan = hRandevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi).ToList();
                return new HizmetCiroDto(h.Id, h.Ad, hRandevular.Count(), tamamlanan.Count, tamamlanan.Sum(r => r.Ucret));
            })
            .OrderByDescending(s => s.Ciro)
            .ThenByDescending(s => s.RandevuSayisi)
            .ThenBy(s => s.HizmetAdi)
            .ToList();

        return new HizmetCiroRaporuDto(
            baslangic,
            bitis,
            satirlar.Sum(s => s.RandevuSayisi),
            satirlar.Sum(s => s.TamamlananSayisi),
            satirlar.Sum(s => s.Ciro),
            satirlar);
    }
}
