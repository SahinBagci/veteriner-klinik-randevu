using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Veteriner paneli (/VeterinerPaneli): randevuları onaylama, reddetme ve tamamlama.
// Veteriner yalnızca kendi randevularını, Admin bütün randevuları yönetir.
// Yetki kontrolü RandevuService'te: başka hekimin randevusu için servis "bulunamadı" döner.
[Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
public class VeterinerPaneliController : Controller
{
    private readonly IRandevuService _randevuServisi;

    public VeterinerPaneliController(IRandevuService randevuServisi)
    {
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Durum filtresi: /VeterinerPaneli?durum=Bekliyor
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        bool adminMi = User.IsInRole(Roller.Admin);
        var randevular = adminMi
            ? await _randevuServisi.TumuAsync()
            : await _randevuServisi.VeterinerRandevulariAsync(KullaniciId);

        var model = new VeterinerPaneliViewModel
        {
            AdminMi = adminMi,
            SeciliDurum = durum,
            ToplamSayi = randevular.Count,
            DurumSayilari = randevular
                .GroupBy(r => r.Durum)
                .ToDictionary(g => g.Key, g => g.Count()),
            Randevular = durum == null
                ? randevular
                : randevular.Where(r => r.Durum == durum).ToList()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, RandevuDurumu? durum)
    {
        var sonuc = await _randevuServisi.OnaylaAsync(id, KullaniciId);
        MesajYaz(sonuc, "Randevu onaylandı.");
        return RedirectToAction(nameof(Index), new { durum });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, RandevuDurumu? durum)
    {
        var sonuc = await _randevuServisi.TamamlaAsync(id, KullaniciId);
        MesajYaz(sonuc, "Randevu tamamlandı.");
        return RedirectToAction(nameof(Index), new { durum });
    }

    // Ret için ayrı sayfa: randevu özeti ve isteğe bağlı red nedeni.
    [HttpGet]
    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id, KullaniciId);
        if (randevu == null)
            return NotFound();

        return View(new RandevuReddetViewModel { Id = id, Randevu = randevu });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet([Bind("Id,Neden")] RandevuReddetViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _randevuServisi.ReddetAsync(model.Id, KullaniciId, model.Neden);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu reddedildi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        model.Randevu = await _randevuServisi.GetirAsync(model.Id, KullaniciId);
        if (model.Randevu == null)
            return NotFound();
        return View(model);
    }

    private void MesajYaz(IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili)
            TempData["Mesaj"] = basariMesaji;
        else
            TempData["Hata"] = sonuc.Hata;
    }
}
