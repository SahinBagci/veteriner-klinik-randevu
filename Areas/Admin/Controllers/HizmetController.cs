using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Hizmet yönetimi: listeleme, ekleme, düzenleme, silme. Kurallar HizmetService'te.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly IHizmetService _hizmetServisi;
    private readonly IKlinikService _klinikServisi;

    public HizmetController(IHizmetService hizmetServisi, IKlinikService klinikServisi)
    {
        _hizmetServisi = hizmetServisi;
        _klinikServisi = klinikServisi;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _hizmetServisi.ListeleAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await KlinikListesiHazirlaAsync();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // [Bind]: yalnızca formdaki alanlar alınır (Id veya Klinik.Ad gibi ek alanlar yok sayılır).
    public async Task<IActionResult> Create([Bind("KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _hizmetServisi.EkleAsync(hizmet);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Hizmet eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        // Hata varsa form, girilen değerlerle tekrar gösterilir.
        await KlinikListesiHazirlaAsync();
        return View(hizmet);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _hizmetServisi.GetirAsync(id);
        if (hizmet == null)
            return NotFound();

        await KlinikListesiHazirlaAsync();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var sonuc = await _hizmetServisi.GuncelleAsync(hizmet);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Hizmet güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await KlinikListesiHazirlaAsync();
        return View(hizmet);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _hizmetServisi.GetirAsync(id);
        if (hizmet == null)
            return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _hizmetServisi.SilAsync(id);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Hizmet silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // Formdaki klinik seçim kutusu için liste.
    private async Task KlinikListesiHazirlaAsync()
    {
        var klinikler = await _klinikServisi.ListeleAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad));
    }
}
