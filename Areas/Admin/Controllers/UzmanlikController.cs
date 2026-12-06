using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Uzmanlık alanları yönetimi. Kurallar UzmanlikService'te.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanlikController : Controller
{
    private readonly IUzmanlikService _uzmanlikServisi;

    public UzmanlikController(IUzmanlikService uzmanlikServisi)
    {
        _uzmanlikServisi = uzmanlikServisi;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _uzmanlikServisi.ListeleAsync());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad")] Uzmanlik uzmanlik)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _uzmanlikServisi.EkleAsync(uzmanlik);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Uzmanlık eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(uzmanlik);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var uzmanlik = await _uzmanlikServisi.GetirAsync(id);
        if (uzmanlik == null)
            return NotFound();
        return View(uzmanlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Ad")] Uzmanlik uzmanlik)
    {
        if (id != uzmanlik.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var sonuc = await _uzmanlikServisi.GuncelleAsync(uzmanlik);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Uzmanlık güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(uzmanlik);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var uzmanlik = await _uzmanlikServisi.GetirAsync(id);
        if (uzmanlik == null)
            return NotFound();
        return View(uzmanlik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _uzmanlikServisi.SilAsync(id);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Uzmanlık silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }
}
