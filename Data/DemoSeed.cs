using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Data;

// Sunum ve deneme için demo veri: 2 üye, 3 hayvan, aşı kayıtları, geçmiş ve gelecek randevular, muayene notları.
// Yalnızca demo üye hesabı yokken çalışır; uygulama her açıldığında tekrar eklemez.
// Tarihler bugüne göre hesaplanır: sunum hangi gün yapılırsa yapılsın gecikmiş ve yaklaşan aşı, geçmiş ve
// gelecek randevu olur. Hayvan, aşı, gelecek randevu ve muayene notu MVC ile aynı servislerden geçer.
public static class DemoSeed
{
    // Demo üye hesapları (parola Admin hesaplarıyla aynı: "sau").
    public const string AliEmail = "ali@demo.test";
    public const string AyseEmail = "ayse@demo.test";

    public static async Task BaslatAsync(IServiceProvider servisler)
    {
        var db = servisler.GetRequiredService<ApplicationDbContext>();
        var kullanicilar = servisler.GetRequiredService<UserManager<Kullanici>>();

        if (await kullanicilar.FindByEmailAsync(AliEmail) != null)
            return;

        // Demo randevular KlinikSeed'deki veterinere alınır; veteriner yoksa demo veri eklenmez.
        var veterinerHesabi = await kullanicilar.FindByEmailAsync(KlinikSeed.VeterinerEmail);
        var veteriner = veterinerHesabi == null
            ? null
            : await db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == veterinerHesabi.Id);
        if (veteriner == null)
            return;

        // Demo veri tek transaction'da eklenir: bir adım başarısız olursa hepsi geri alınır ve
        // uygulama demo verisi olmadan açılmaya devam eder (asıl seed'den farklı olarak açılışı durdurmaz).
        await using var islem = await db.Database.BeginTransactionAsync();
        try
        {
            await EkleAsync(servisler, db, kullanicilar, veteriner, veterinerHesabi!);
            await islem.CommitAsync();
        }
        catch (Exception hata)
        {
            await islem.RollbackAsync();
            var gunluk = servisler.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoSeed));
            gunluk.LogWarning(hata, "Demo veri eklenemedi, uygulama demo verisi olmadan açılıyor.");
        }
    }

    private static async Task EkleAsync(IServiceProvider servisler, ApplicationDbContext db,
        UserManager<Kullanici> kullanicilar, Veteriner veteriner, Kullanici veterinerHesabi)
    {
        var hayvanServisi = servisler.GetRequiredService<IEvcilHayvanService>();
        var asiServisi = servisler.GetRequiredService<IAsiService>();
        var randevuServisi = servisler.GetRequiredService<IRandevuService>();
        var notServisi = servisler.GetRequiredService<IMuayeneNotuService>();

        var bugun = DateOnly.FromDateTime(DateTime.Now);

        // 1) Üyeler
        var ali = await UyeEkleAsync(kullanicilar, AliEmail, "Ali Veli");
        var ayse = await UyeEkleAsync(kullanicilar, AyseEmail, "Ayşe Kaya");

        // 2) Hayvanlar (Işık: MCP'de "IŞIK" yazınca Türkçe harfle bulunduğunu göstermek için)
        var pamuk = await HayvanEkleAsync(hayvanServisi, ali.Id, "Pamuk", "Kedi", "Tekir", bugun.AddYears(-3), 4.2m);
        var karabas = await HayvanEkleAsync(hayvanServisi, ali.Id, "Karabaş", "Köpek", "Golden Retriever", bugun.AddYears(-5), 28.5m);
        var isik = await HayvanEkleAsync(hayvanServisi, ayse.Id, "Işık", "Kedi", "Van", bugun.AddYears(-1), 3.1m);

        // 3) Aşılar: Pamuk'un kuduzu gecikmiş, karması yaklaşıyor.
        // Karabaş'ın iki karma kaydı var; yaklaşanlarda yalnızca yenisinin sonraki dozu görünür.
        await AsiEkleAsync(asiServisi, ali.Id, pamuk, "Kuduz", bugun.AddYears(-1).AddDays(-10), bugun.AddDays(-10));
        await AsiEkleAsync(asiServisi, ali.Id, pamuk, "Karma", bugun.AddMonths(-1), bugun.AddMonths(1));
        await AsiEkleAsync(asiServisi, ali.Id, karabas, "Kuduz", bugun.AddMonths(-6), bugun.AddMonths(6));
        await AsiEkleAsync(asiServisi, ali.Id, karabas, "Karma", bugun.AddMonths(-13), bugun.AddMonths(-1));
        await AsiEkleAsync(asiServisi, ali.Id, karabas, "Karma", bugun.AddMonths(-1), bugun.AddMonths(11));
        await AsiEkleAsync(asiServisi, ali.Id, karabas, "İç Parazit", bugun.AddDays(-40), null);
        await AsiEkleAsync(asiServisi, ayse.Id, isik, "Karma", bugun.AddDays(-20), bugun.AddDays(10));

        // 4) Geçmiş randevular: servis geçmiş saate randevu almaya izin vermediği için doğrudan eklenir.
        // Süre ve ücret yine hizmetten kopyalanır; saatler hekimin müsaitliği (hafta içi 09:00-17:00) içindedir.
        var muayene = await HizmetAsync(db, "Muayene");
        var asi = await HizmetAsync(db, "Aşı");
        var disTemizligi = await HizmetAsync(db, "Diş Temizliği");
        var tiras = await HizmetAsync(db, "Tıraş ve Bakım");

        var r1 = GecmisRandevuEkle(db, pamuk, muayene, veteriner, OncekiIsGunu(bugun, 7), new TimeOnly(10, 0), RandevuDurumu.Tamamlandi);
        var r2 = GecmisRandevuEkle(db, karabas, disTemizligi, veteriner, OncekiIsGunu(bugun, 5), new TimeOnly(14, 0), RandevuDurumu.Tamamlandi);
        GecmisRandevuEkle(db, isik, muayene, veteriner, OncekiIsGunu(bugun, 3), new TimeOnly(11, 0), RandevuDurumu.Tamamlandi);
        GecmisRandevuEkle(db, pamuk, asi, veteriner, OncekiIsGunu(bugun, 4), new TimeOnly(9, 30), RandevuDurumu.IptalEdildi);
        var r5 = GecmisRandevuEkle(db, karabas, tiras, veteriner, OncekiIsGunu(bugun, 2), new TimeOnly(15, 0), RandevuDurumu.Reddedildi);
        r5.RedNedeni = "Hekim o gün izinliydi; başka bir gün için randevu alabilirsiniz.";
        await db.SaveChangesAsync();

        // Muayene notları veterinerin hesabıyla, servis üzerinden (Işık'ın muayenesine not yazılmadı: "Not Yaz" görünür).
        await NotEkleAsync(notServisi, r1.Id, veterinerHesabi.Id,
            "Genel kontrol yapıldı, kilo ideal. Kuduz aşısının gecikmiş dozu için aşı randevusu önerildi.");
        await NotEkleAsync(notServisi, r2.Id, veterinerHesabi.Id,
            "Diş taşı temizlendi, diş eti hafif kızarık. Bir hafta yumuşak mama önerildi.");

        // 5) Gelecek randevular: RandevuService ile, uygun saatler listesinden ilk boş saate alınır.
        await GelecekRandevuEkleAsync(randevuServisi, ali.Id, pamuk, asi, veteriner, SonrakiIsGunu(bugun, 1));
        var onaylanacak = await GelecekRandevuEkleAsync(randevuServisi, ali.Id, karabas, muayene, veteriner, SonrakiIsGunu(bugun, 2));
        await GelecekRandevuEkleAsync(randevuServisi, ayse.Id, isik, muayene, veteriner, SonrakiIsGunu(bugun, 3));

        var onay = await randevuServisi.OnaylaAsync(onaylanacak, veterinerHesabi.Id);
        if (!onay.Basarili)
            throw new InvalidOperationException("Demo randevu onaylanamadı: " + onay.Hata);
    }

    private static async Task<Kullanici> UyeEkleAsync(UserManager<Kullanici> kullanicilar, string email, string adSoyad)
    {
        var uye = new Kullanici { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = adSoyad };
        var sonuc = await kullanicilar.CreateAsync(uye, "sau");
        if (!sonuc.Succeeded)
            throw new InvalidOperationException($"Demo üye {email} oluşturulamadı: " +
                string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        await kullanicilar.AddToRoleAsync(uye, Roller.Uye);
        return uye;
    }

    private static async Task<EvcilHayvan> HayvanEkleAsync(IEvcilHayvanService servis, string sahipId,
        string ad, string tur, string irk, DateOnly dogumTarihi, decimal kilo)
    {
        var hayvan = new EvcilHayvan { Ad = ad, Tur = tur, Irk = irk, DogumTarihi = dogumTarihi, Kilo = kilo };
        var sonuc = await servis.EkleAsync(hayvan, sahipId);
        if (!sonuc.Basarili)
            throw new InvalidOperationException($"Demo hayvan {ad} eklenemedi: " + sonuc.Hata);
        return hayvan;
    }

    private static async Task AsiEkleAsync(IAsiService servis, string sahipId, EvcilHayvan hayvan,
        string asiAdi, DateOnly yapildigiTarih, DateOnly? sonrakiDoz)
    {
        var kayit = new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = asiAdi,
            YapildigiTarih = yapildigiTarih,
            SonrakiDozTarihi = sonrakiDoz
        };
        var sonuc = await servis.EkleAsync(kayit, sahipId);
        if (!sonuc.Basarili)
            throw new InvalidOperationException($"Demo aşı {asiAdi} eklenemedi: " + sonuc.Hata);
    }

    private static async Task<Hizmet> HizmetAsync(ApplicationDbContext db, string ad)
    {
        return await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == ad)
            ?? throw new InvalidOperationException($"Demo veri için \"{ad}\" hizmeti bulunamadı.");
    }

    private static Randevu GecmisRandevuEkle(ApplicationDbContext db, EvcilHayvan hayvan, Hizmet hizmet,
        Veteriner veteriner, DateOnly gun, TimeOnly saat, RandevuDurumu durum)
    {
        var baslangic = gun.ToDateTime(saat);
        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = veteriner.Id,
            Baslangic = baslangic,
            Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = durum,
            OlusturmaTarihi = baslangic.AddDays(-3)
        };
        db.Randevular.Add(randevu);
        return randevu;
    }

    private static async Task NotEkleAsync(IMuayeneNotuService servis, int randevuId, string veterinerKullaniciId, string notlar)
    {
        var sonuc = await servis.KaydetAsync(randevuId, notlar, veterinerKullaniciId);
        if (!sonuc.Basarili)
            throw new InvalidOperationException("Demo muayene notu eklenemedi: " + sonuc.Hata);
    }

    private static async Task<int> GelecekRandevuEkleAsync(IRandevuService servis, string sahipId,
        EvcilHayvan hayvan, Hizmet hizmet, Veteriner veteriner, DateOnly gun)
    {
        var saatler = await servis.UygunSaatleriGetirAsync(hizmet.Id, gun, veteriner.Id);
        if (saatler.Count == 0)
            throw new InvalidOperationException($"Demo randevu için {gun:dd.MM.yyyy} günü boş saat bulunamadı.");

        var istek = new RandevuOlusturDto(hayvan.Id, hizmet.Id, veteriner.Id, saatler[0].Baslangic);
        var sonuc = await servis.OlusturAsync(istek, sahipId);
        if (!sonuc.Basarili)
            throw new InvalidOperationException("Demo randevu oluşturulamadı: " + sonuc.Hata);
        return sonuc.Id!.Value;
    }

    // Bugünden geriye/ileriye n'inci iş günü (cumartesi ve pazar atlanır; hekim hafta içi müsait).
    private static DateOnly OncekiIsGunu(DateOnly bugun, int n) => IsGunuBul(bugun, n, -1);
    private static DateOnly SonrakiIsGunu(DateOnly bugun, int n) => IsGunuBul(bugun, n, 1);

    private static DateOnly IsGunuBul(DateOnly bugun, int n, int yon)
    {
        var gun = bugun;
        while (n > 0)
        {
            gun = gun.AddDays(yon);
            if (gun.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                n--;
        }
        return gun;
    }
}
