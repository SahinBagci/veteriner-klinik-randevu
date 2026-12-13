using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Kayıt, giriş ve çıkış.
// UserManager: kullanıcı oluşturma, rol verme. SignInManager: parola kontrolü ve giriş çerezi.
public class AccountController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public AccountController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(KayitViewModel model)
    {
        // Sunucu tarafı validation: istemci kontrolü atlanmış olsa da burada tekrar kontrol edilir.
        if (!ModelState.IsValid)
            return View(model);

        // Baştaki/sondaki boşluklar atılır (" Ali Veli " -> "Ali Veli"). Yalnız boşluktan oluşan ad
        // [Required] tarafından zaten reddedildiği için kırpılan ad boş kalmaz.
        model.AdSoyad = model.AdSoyad.Trim();

        if (await _kullaniciYoneticisi.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle kayıtlı bir hesap var.");
            return View(model);
        }

        // Giriş e-postayla yapıldığı için UserName = Email.
        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad
        };

        // CreateAsync parolayı hash'leyerek kaydeder.
        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Parola);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        // Kayıt sayfasından gelen herkes yalnızca Üye olur.
        // Veteriner hesabını Admin açar, Admin hesabı yalnızca seed ile oluşur.
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);

        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // Yetki isteyen bir sayfadan yönlendirildiyse girişten sonra oraya dönülür.
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            // "Beni hatırla"ya elle geçersiz değer (ör. "abc") gönderilirse bu değer ModelState'te kalır ve
            // checkbox yeniden çizilirken bool'a çevrilemeyip 500 verir. Kayıt silinince model değeri (false) kullanılır.
            ModelState.Remove(nameof(model.BeniHatirla));
            return View(model);
        }

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            model.Email, model.Parola, model.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            // E-postanın mı parolanın mı yanlış olduğu söylenmez; hesap varlığı dışarı sızmaz.
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return View(model);
        }

        // Yalnızca site içi adreslere dönülür; dışarıdan verilen adrese yönlendirme (open redirect) engellenir.
        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    // Çıkış POST ile yapılır; bir bağlantıya tıklatılarak kullanıcının çıkışı yaptırılamaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Giriş yapmış ama yetkisi olmayan kullanıcı (ör. Üye, Admin sayfasına girmeye çalışırsa) buraya gelir.
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
