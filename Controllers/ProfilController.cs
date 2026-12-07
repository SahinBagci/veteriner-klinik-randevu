using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// Giriş yapan kullanıcının kendi profili ve kişisel MCP anahtarı.
// Adreste id yok; her işlem çerezdeki kullanıcı id'siyle yapılır, başka birinin profili açılamaz.
[Authorize]
public class ProfilController : Controller
{
    private readonly IKullaniciService _kullaniciServisi;

    public ProfilController(IKullaniciService kullaniciServisi)
    {
        _kullaniciServisi = kullaniciServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var profil = await _kullaniciServisi.ProfilGetirAsync(KullaniciId);
        if (profil == null)
            return NotFound();
        return View(profil);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarUret()
    {
        var sonuc = await _kullaniciServisi.McpAnahtariUretAsync(KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Yeni MCP anahtarı oluşturuldu. Varsa eski anahtar artık çalışmaz.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil()
    {
        await _kullaniciServisi.McpAnahtariSilAsync(KullaniciId);
        TempData["Mesaj"] = "MCP anahtarı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
