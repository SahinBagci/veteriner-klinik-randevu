using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Üyenin kendi hayvanları: listeleme, detay, ekleme, düzenleme, silme.
// Sahiplik kontrolü serviste; controller her çağrıda giriş yapan kullanıcının id'sini verir.
// Yalnızca Üye rolü: hayvan kaydı hayvan sahiplerine ait; veteriner ve Admin bu sayfaları kullanmaz.
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanService _hayvanServisi;
    private readonly IAsiService _asiServisi;

    public EvcilHayvanController(IEvcilHayvanService hayvanServisi, IAsiService asiServisi)
    {
        _hayvanServisi = hayvanServisi;
        _asiServisi = asiServisi;
    }

    // Giriş yapan kullanıcının id'si (giriş çerezindeki NameIdentifier bilgisi).
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        return View(await _hayvanServisi.KullaniciHayvanlariAsync(KullaniciId));
    }

    public async Task<IActionResult> Details(int id)
    {
        // Başkasının hayvanıysa servis null döner; 404 verilir, kaydın varlığı da belli edilmez.
        var hayvan = await _hayvanServisi.GetirAsync(id, KullaniciId);
        if (hayvan == null)
            return NotFound();

        // Hayvan kullanıcıya ait olduğu için takvim null dönmez.
        var takvim = await _asiServisi.TakvimGetirAsync(id, KullaniciId);
        return View(new EvcilHayvanDetayViewModel { Hayvan = hayvan, Takvim = takvim! });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Now) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // SahipId [Bind] listesinde yok: formdan gelmez, serviste giriş yapan kullanıcıya atanır.
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
    {
        // SahipId entity'de [Required]; formdan gelmediği için doğrulamadan çıkarılır.
        ModelState.Remove(nameof(EvcilHayvan.SahipId));

        if (ModelState.IsValid)
        {
            var sonuc = await _hayvanServisi.EkleAsync(hayvan, KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        return View(hayvan);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _hayvanServisi.GetirAsync(id, KullaniciId);
        if (hayvan == null)
            return NotFound();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
    {
        if (id != hayvan.Id)
            return BadRequest();

        ModelState.Remove(nameof(EvcilHayvan.SahipId));

        if (ModelState.IsValid)
        {
            var sonuc = await _hayvanServisi.GuncelleAsync(hayvan, KullaniciId);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        return View(hayvan);
    }

    // Silme iki adımlı: önce onay sayfası (GET), sonra asıl silme (POST).
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _hayvanServisi.GetirAsync(id, KullaniciId);
        if (hayvan == null)
            return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _hayvanServisi.SilAsync(id, KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Hayvan silindi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }
}
