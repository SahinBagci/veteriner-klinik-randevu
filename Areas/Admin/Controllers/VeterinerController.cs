using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Veteriner yönetimi: hekim bilgileri, giriş hesabı, uzmanlıklar, hizmetler ve müsaitlik saatleri.
// Kurallar VeterinerService'te.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly IVeterinerService _veterinerServisi;
    private readonly IKlinikService _klinikServisi;
    private readonly IHizmetService _hizmetServisi;
    private readonly IUzmanlikService _uzmanlikServisi;

    public VeterinerController(IVeterinerService veterinerServisi, IKlinikService klinikServisi,
        IHizmetService hizmetServisi, IUzmanlikService uzmanlikServisi)
    {
        _veterinerServisi = veterinerServisi;
        _klinikServisi = klinikServisi;
        _hizmetServisi = hizmetServisi;
        _uzmanlikServisi = uzmanlikServisi;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _veterinerServisi.ListeleAsync());
    }

    // Detay sayfası: bilgiler + müsaitlik saatleri listesi ve ekleme formu.
    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await _veterinerServisi.GetirAsync(id);
        if (veteriner == null)
            return NotFound();
        return View(veteriner);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await SecimListeleriHazirlaAsync();
        return View(new VeterinerFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel form)
    {
        // Yeni veterinerin giriş hesabı açılacağı için parola zorunlu.
        if (string.IsNullOrEmpty(form.Parola))
            ModelState.AddModelError(nameof(form.Parola), "Parola zorunludur.");

        if (ModelState.IsValid)
        {
            var veteriner = new Veteriner { KlinikId = form.KlinikId, AdSoyad = form.AdSoyad, Telefon = form.Telefon };
            var sonuc = await _veterinerServisi.EkleAsync(veteriner, form.Email, form.Parola!, form.UzmanlikIdleri, form.HizmetIdleri);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Veteriner eklendi. Şimdi müsaitlik saatlerini ekleyebilirsiniz.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await SecimListeleriHazirlaAsync();
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _veterinerServisi.GetirAsync(id);
        if (veteriner == null)
            return NotFound();

        var form = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            KlinikId = veteriner.KlinikId,
            AdSoyad = veteriner.AdSoyad,
            Telefon = veteriner.Telefon,
            Email = veteriner.Kullanici?.Email ?? string.Empty,
            UzmanlikIdleri = veteriner.VeterinerUzmanliklari.Select(vu => vu.UzmanlikId).ToList(),
            HizmetIdleri = veteriner.VeterinerHizmetleri.Select(vh => vh.HizmetId).ToList()
        };
        await SecimListeleriHazirlaAsync();
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VeterinerFormViewModel form)
    {
        if (id != form.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var veteriner = new Veteriner { Id = form.Id, KlinikId = form.KlinikId, AdSoyad = form.AdSoyad, Telefon = form.Telefon };
            var sonuc = await _veterinerServisi.GuncelleAsync(veteriner, form.Email, form.Parola, form.UzmanlikIdleri, form.HizmetIdleri);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Veteriner güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await SecimListeleriHazirlaAsync();
        return View(form);
    }

    // Silme iki adımlı: önce onay sayfası (GET), sonra asıl silme (POST).
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _veterinerServisi.GetirAsync(id);
        if (veteriner == null)
            return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _veterinerServisi.SilAsync(id);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Veteriner ve giriş hesabı silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle([Bind("VeterinerId,Gun,Baslangic,Bitis")] VeterinerMusaitlik musaitlik)
    {
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = "Gün, başlangıç ve bitiş saatini girin.";
            return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
        }

        var sonuc = await _veterinerServisi.MusaitlikEkleAsync(musaitlik);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Müsaitlik eklendi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
    {
        var sonuc = await _veterinerServisi.MusaitlikSilAsync(id, veterinerId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Müsaitlik silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id = veterinerId });
    }

    // Formdaki klinik seçim kutusu, uzmanlık ve hizmet onay kutuları için listeler.
    private async Task SecimListeleriHazirlaAsync()
    {
        var klinikler = await _klinikServisi.ListeleAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad));
        ViewBag.Uzmanliklar = await _uzmanlikServisi.ListeleAsync();
        ViewBag.Hizmetler = await _hizmetServisi.ListeleAsync();
    }
}
