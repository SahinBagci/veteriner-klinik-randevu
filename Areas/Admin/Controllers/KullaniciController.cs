using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Kullanıcı listesi (yalnızca görüntüleme). Rol filtresi: /Admin/Kullanici?rol=Uye
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KullaniciController : Controller
{
    private readonly IKullaniciService _kullaniciServisi;

    public KullaniciController(IKullaniciService kullaniciServisi)
    {
        _kullaniciServisi = kullaniciServisi;
    }

    public async Task<IActionResult> Index(string? rol)
    {
        ViewData["SeciliRol"] = rol;
        return View(await _kullaniciServisi.ListeleAsync(rol));
    }
}
