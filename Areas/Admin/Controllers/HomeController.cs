using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin panelinin giriş sayfası (/Admin).
// Şimdilik yönetim sayfalarına bağlantılar var; özet bilgiler 7 Aralık'ta eklenecek.
// [Area("Admin")]: bu controller Admin alanına ait, view'ları Areas/Admin/Views altında aranır.
// [Authorize(Roles = Roller.Admin)]: yalnızca Admin rolündeki kullanıcılar girebilir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
