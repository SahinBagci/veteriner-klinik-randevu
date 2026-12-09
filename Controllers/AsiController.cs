using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// Hayvan sahibinin aşı kayıtları: ekleme, düzenleme, silme. Liste hayvanın detay sayfasında.
// Sahiplik kontrolü serviste; başkasının hayvanına veya kaydına erişimde 404 döner.
// Yalnızca Üye rolü: hayvan kaydı hayvan sahiplerine ait; veteriner ve Admin bu sayfaları kullanmaz.
[Authorize(Roles = Roller.Uye)]
public class AsiController : Controller
{
    private readonly IAsiService _asiServisi;
    private readonly IEvcilHayvanService _hayvanServisi;

    public AsiController(IAsiService asiServisi, IEvcilHayvanService hayvanServisi)
    {
        _asiServisi = asiServisi;
        _hayvanServisi = hayvanServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // /Asi/Create?evcilHayvanId=3
    [HttpGet]
    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        var hayvan = await _hayvanServisi.GetirAsync(evcilHayvanId, KullaniciId);
        if (hayvan == null)
            return NotFound();

        ViewData["HayvanAdi"] = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvan.Id, YapildigiTarih = DateOnly.FromDateTime(DateTime.Now) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // EvcilHayvanId formdaki gizli alandan gelir; değiştirilmiş olabileceği için sahipliği yeniden kontrol edilir.
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi kayit)
    {
        var hayvan = await _hayvanServisi.GetirAsync(kayit.EvcilHayvanId, KullaniciId);
        if (hayvan == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await _asiServisi.EkleAsync(kayit, KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Aşı kaydı eklendi.";
                return RedirectToAction("Details", "EvcilHayvan", new { id = hayvan.Id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        ViewData["HayvanAdi"] = hayvan.Ad;
        return View(kayit);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await _asiServisi.GetirAsync(id, KullaniciId);
        if (kayit == null)
            return NotFound();

        ViewData["HayvanAdi"] = kayit.EvcilHayvan!.Ad;
        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // EvcilHayvanId [Bind] listesinde yok: kayıt başka bir hayvana taşınamaz.
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi kayit)
    {
        if (id != kayit.Id)
            return BadRequest();

        var mevcut = await _asiServisi.GetirAsync(id, KullaniciId);
        if (mevcut == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await _asiServisi.GuncelleAsync(kayit, KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Aşı kaydı güncellendi.";
                return RedirectToAction("Details", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        kayit.EvcilHayvanId = mevcut.EvcilHayvanId;
        ViewData["HayvanAdi"] = mevcut.EvcilHayvan!.Ad;
        return View(kayit);
    }

    // Silme iki adımlı: önce onay sayfası (GET), sonra asıl silme (POST).
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await _asiServisi.GetirAsync(id, KullaniciId);
        if (kayit == null)
            return NotFound();
        return View(kayit);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // Silindikten sonra hayvanın sayfasına dönmek için önce kayıt alınır.
        var kayit = await _asiServisi.GetirAsync(id, KullaniciId);
        if (kayit == null)
            return NotFound();

        var sonuc = await _asiServisi.SilAsync(id, KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Aşı kaydı silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }
}
