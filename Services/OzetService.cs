using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class OzetService : IOzetService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<Kullanici> _kullanicilar;

    public OzetService(ApplicationDbContext db, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _kullanicilar = kullanicilar;
    }

    public async Task<YonetimOzetiDto> GetirAsync()
    {
        var bugun = DateTime.Now.Date;
        var yarin = bugun.AddDays(1);

        var uyeler = await _kullanicilar.GetUsersInRoleAsync(Roller.Uye);

        // Bugünkü randevular: iptal edilen ve reddedilenler sayılmaz.
        int bugunku = await _db.Randevular.CountAsync(r =>
            r.Baslangic >= bugun && r.Baslangic < yarin &&
            r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi);

        return new YonetimOzetiDto(
            UyeSayisi: uyeler.Count,
            VeterinerSayisi: await _db.Veterinerler.CountAsync(),
            HayvanSayisi: await _db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi: await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BugunkuRandevuSayisi: bugunku,
            // Ciro raporuyla aynı kural: iptal edilen ve reddedilen randevular sayılmaz.
            ToplamRandevuSayisi: await _db.Randevular.CountAsync(r =>
                r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi));
    }
}
