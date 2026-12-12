using Microsoft.AspNetCore.Identity;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// Uygulama açılışında çalışan başlangıç verisi.
// Her adım önce kaydın var olup olmadığına bakar; uygulama her açıldığında tekrar eklemez.
public static class SeedData
{
    public static async Task BaslatAsync(IServiceProvider servisler)
    {
        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();

        await RolleriEkleAsync(rolYoneticisi);

        // Ödevde Admin "ogrencinumarasi@sakarya.edu.tr / sau"; iki öğrenci numarası için de hesap açılır.
        await AdminEkleAsync(kullaniciYoneticisi, "G231210066@sakarya.edu.tr", "Şahin Bağcı");
        await AdminEkleAsync(kullaniciYoneticisi, "G231210082@sakarya.edu.tr", "Ebubekir Doğan");

        // Klinik, hizmetler, uzmanlıklar ve 1 veteriner (roller hazır olduktan sonra).
        await KlinikSeed.BaslatAsync(servisler);

        // Demo üyeler, hayvanlar, aşılar ve randevular (klinik ve veteriner hazır olduktan sonra).
        await DemoSeed.BaslatAsync(servisler);
    }

    private static async Task RolleriEkleAsync(RoleManager<IdentityRole> rolYoneticisi)
    {
        string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Uye };

        foreach (var rol in roller)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }
    }

    private static async Task AdminEkleAsync(UserManager<Kullanici> kullaniciYoneticisi, string email, string adSoyad)
    {
        if (await kullaniciYoneticisi.FindByEmailAsync(email) != null)
            return;

        var admin = new Kullanici
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            AdSoyad = adSoyad
        };

        // Parola Identity tarafından hash'lenerek saklanır; düz metin veritabanına yazılmaz.
        var sonuc = await kullaniciYoneticisi.CreateAsync(admin, "sau");

        // Hesap açılamazsa (ör. parola kuralı) hata sessizce geçilmez, uygulama açılışta durur.
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(
                $"{email} hesabı oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));

        await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
    }
}
