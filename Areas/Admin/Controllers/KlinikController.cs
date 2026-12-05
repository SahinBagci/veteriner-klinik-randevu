using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Klinik yönetimi: listeleme, ekleme, düzenleme, silme ve çalışma saatleri.
// Controller ince tutulur: formu alır, servisi çağırır, sonucu gösterir. Kurallar KlinikService'te.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly IKlinikService _klinikServisi;

    public KlinikController(IKlinikService klinikServisi)
    {
        _klinikServisi = klinikServisi;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _klinikServisi.ListeleAsync());
    }

    // Detay sayfası: klinik bilgileri + çalışma saatleri listesi ve ekleme formu.
    public async Task<IActionResult> Details(int id)
    {
        var klinik = await _klinikServisi.GetirAsync(id);
        if (klinik == null)
            return NotFound();
        return View(klinik);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // [Bind]: yalnızca formdaki alanlar alınır. Böylece forma elle eklenen başka alanlarla
    // (ör. Id veya Hizmetler[0].Ad) istenmeyen kayıt oluşturulamaz.
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon")] Klinik klinik)
    {
        // Sunucu tarafı validation: tarayıcıdaki kontrol atlanmış olsa da burada tekrar kontrol edilir.
        if (!ModelState.IsValid)
            return View(klinik);

        var sonuc = await _klinikServisi.EkleAsync(klinik);
        TempData["Mesaj"] = "Klinik eklendi. Şimdi çalışma saatlerini ekleyebilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = sonuc.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await _klinikServisi.GetirAsync(id);
        if (klinik == null)
            return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // id adresten (/Admin/Klinik/Edit/5), klinik formdan gelir; ikisi aynı olmalı.
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Ad,Adres,Telefon")] Klinik klinik)
    {
        if (id != klinik.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(klinik);

        var sonuc = await _klinikServisi.GuncelleAsync(klinik);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(klinik);
        }

        TempData["Mesaj"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Silme iki adımlı: önce onay sayfası (GET), sonra asıl silme (POST).
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await _klinikServisi.GetirAsync(id);
        if (klinik == null)
            return NotFound();
        return View(klinik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _klinikServisi.SilAsync(id);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Klinik silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatiEkle([Bind("KlinikId,Gun,Baslangic,Bitis")] CalismaSaati saat)
    {
        // Gün ve saatler zorunlu; boş gelirse model doğrulaması yakalar.
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = "Gün, açılış ve kapanış saatini girin.";
            return RedirectToAction(nameof(Details), new { id = saat.KlinikId });
        }

        var sonuc = await _klinikServisi.CalismaSaatiEkleAsync(saat);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Çalışma saati eklendi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id = saat.KlinikId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatiSil(int id, int klinikId)
    {
        var sonuc = await _klinikServisi.CalismaSaatiSilAsync(id, klinikId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Çalışma saati silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id = klinikId });
    }
}
