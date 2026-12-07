using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin panelinin giriş sayfası (/Admin): özet sayılar ve yönetim sayfalarına bağlantılar.
// [Area("Admin")]: bu controller Admin alanına ait, view'ları Areas/Admin/Views altında aranır.
// [Authorize(Roles = Roller.Admin)]: yalnızca Admin rolündeki kullanıcılar girebilir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HomeController : Controller
{
    private readonly IOzetService _ozetServisi;

    public HomeController(IOzetService ozetServisi)
    {
        _ozetServisi = ozetServisi;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _ozetServisi.GetirAsync());
    }
}
