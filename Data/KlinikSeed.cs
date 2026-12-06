using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Data;

// Başlangıç klinik verisi: 1 klinik (çalışma saatleriyle), hizmetler, uzmanlıklar ve 1 veteriner.
// Yalnızca veritabanında hiç klinik yokken çalışır; uygulama her açıldığında tekrar eklemez.
// Veteriner, Admin panelindekiyle aynı servis üzerinden eklenir (giriş hesabı da açılır).
public static class KlinikSeed
{
    // Demo veteriner hesabı (parola Admin hesaplarıyla aynı: "sau").
    public const string VeterinerEmail = "veteriner@klinik.test";

    public static async Task BaslatAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<ApplicationDbContext>();
        if (await db.Klinikler.AnyAsync())
            return;

        var klinik = new Klinik
        {
            Ad = "Sakarya Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "0264 000 00 00"
        };

        // Hafta içi 09:00-18:00, cumartesi 09:00-13:00
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            klinik.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(18, 0) });
        klinik.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Saturday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(13, 0) });

        klinik.Hizmetler.AddRange(new[]
        {
            new Hizmet { Ad = "Muayene", Aciklama = "Genel sağlık kontrolü", SureDakika = 30, Ucret = 500m },
            new Hizmet { Ad = "Aşı", Aciklama = "Karma, kuduz, iç-dış parazit aşıları", SureDakika = 15, Ucret = 350m },
            new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 2500m },
            new Hizmet { Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1200m },
            new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 600m }
        });

        var uzmanliklar = new[] { "Küçük Hayvan", "Egzotik Hayvan", "Cerrahi", "Dermatoloji" }
            .Select(ad => new Uzmanlik { Ad = ad })
            .ToList();

        db.Klinikler.Add(klinik);
        db.Uzmanliklar.AddRange(uzmanliklar);
        await db.SaveChangesAsync();

        // Veteriner: tüm hizmetleri verir, küçük hayvan ve cerrahi uzmanı, hafta içi 09:00-17:00 müsait.
        var veterinerServisi = servisler.GetRequiredService<IVeterinerService>();
        var veteriner = new Veteriner { KlinikId = klinik.Id, AdSoyad = "Dr. Ayşe Yılmaz", Telefon = "0532 000 00 00" };
        var sonuc = await veterinerServisi.EkleAsync(veteriner, VeterinerEmail, "sau",
            uzmanliklar.Where(u => u.Ad is "Küçük Hayvan" or "Cerrahi").Select(u => u.Id).ToList(),
            klinik.Hizmetler.Select(h => h.Id).ToList());
        if (!sonuc.Basarili)
            throw new InvalidOperationException("Seed veteriner eklenemedi: " + sonuc.Hata);

        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            var musaitlik = new VeterinerMusaitlik { VeterinerId = sonuc.Id!.Value, Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) };
            var eklendi = await veterinerServisi.MusaitlikEkleAsync(musaitlik);
            if (!eklendi.Basarili)
                throw new InvalidOperationException("Seed müsaitlik eklenemedi: " + eklendi.Hata);
        }
    }
}
