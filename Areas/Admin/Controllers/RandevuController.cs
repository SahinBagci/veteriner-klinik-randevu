using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin randevu yönetimi: listeleme, düzenleme, silme.
// Düzenleme yalnızca bekleyen/onaylanmış randevuda; kapanmış randevular (tamamlandı, reddedildi,
// iptal edildi) yalnızca görüntülenir veya silinir. Kurallar ve Admin rol kontrolü RandevuService'te.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuServisi;
    private readonly IHizmetService _hizmetServisi;
    private readonly IVeterinerService _veterinerServisi;

    public RandevuController(IRandevuService randevuServisi, IHizmetService hizmetServisi,
        IVeterinerService veterinerServisi)
    {
        _randevuServisi = randevuServisi;
        _hizmetServisi = hizmetServisi;
        _veterinerServisi = veterinerServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Durum filtresi: /Admin/Randevu?durum=Onaylandi
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var randevular = await _randevuServisi.TumuAsync();
        return View(new AdminRandevuListeViewModel
        {
            SeciliDurum = durum,
            ToplamSayi = randevular.Count,
            DurumSayilari = randevular.GroupBy(r => r.Durum).ToDictionary(g => g.Key, g => g.Count()),
            Randevular = durum == null ? randevular : randevular.Where(r => r.Durum == durum).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id, KullaniciId);
        if (randevu == null)
            return NotFound();

        if (!AcikMi(randevu))
        {
            TempData["Hata"] = "Kapanmış randevu düzenlenemez.";
            return RedirectToAction(nameof(Index));
        }

        var model = new AdminRandevuDuzenleViewModel
        {
            Id = randevu.Id,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.Baslangic),
            Saat = TimeOnly.FromDateTime(randevu.Baslangic),
            Randevu = randevu
        };
        await ListeleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        [Bind("Id,HizmetId,VeterinerId,Tarih,Saat")] AdminRandevuDuzenleViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var randevu = await _randevuServisi.GetirAsync(id, KullaniciId);
        if (randevu == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            // Hayvan formdan alınmaz; randevunun kendi hayvanı korunur.
            var istek = new RandevuOlusturDto(randevu.EvcilHayvanId, model.HizmetId!.Value,
                model.VeterinerId!.Value, model.Tarih!.Value.ToDateTime(model.Saat!.Value));

            var sonuc = await _randevuServisi.GuncelleAsync(id, istek, KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            // Servisin nedeni (çakışma, müsaitlik, kapanmış randevu ...) formun üstünde gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        model.Randevu = randevu;
        await ListeleriDoldurAsync(model);
        return View(model);
    }

    // Silme iki adımlı: önce onay sayfası (GET), sonra asıl silme (POST).
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id, KullaniciId);
        if (randevu == null)
            return NotFound();
        return View(randevu);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _randevuServisi.SilAsync(id, KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Randevu silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // Düzenlenebilir durumlar: Bekliyor ve Onaylandi (servis de aynı kuralı uygular).
    private static bool AcikMi(RandevuDto r) =>
        r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi;

    private async Task ListeleriDoldurAsync(AdminRandevuDuzenleViewModel model)
    {
        model.Hizmetler = await _hizmetServisi.ListeleAsync();
        model.Veterinerler = await _veterinerServisi.ListeleAsync();
    }
}
