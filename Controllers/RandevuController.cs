using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Üyenin randevuları: randevu alma (/Randevu/Al), Randevularım (/Randevu), detay ve iptal.
// Müsaitlik ve çakışma kuralları RandevuService'te; uygun değilse servisin verdiği neden
// formun üstünde uyarı olarak gösterilir.
// Yalnızca Üye rolü: veteriner ve Admin hayvan sahibi olarak randevu almaz.
[Authorize(Roles = Roller.Uye)]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuServisi;
    private readonly IEvcilHayvanService _hayvanServisi;
    private readonly IHizmetService _hizmetServisi;
    private readonly IVeterinerService _veterinerServisi;
    private readonly IMuayeneNotuService _notServisi;

    public RandevuController(IRandevuService randevuServisi, IEvcilHayvanService hayvanServisi,
        IHizmetService hizmetServisi, IVeterinerService veterinerServisi, IMuayeneNotuService notServisi)
    {
        _randevuServisi = randevuServisi;
        _hayvanServisi = hayvanServisi;
        _hizmetServisi = hizmetServisi;
        _veterinerServisi = veterinerServisi;
        _notServisi = notServisi;
    }

    // Giriş yapan kullanıcının id'si (giriş çerezindeki NameIdentifier bilgisi).
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Randevularım: kullanıcının bütün hayvanlarının randevuları (servis SahipId ile filtreler).
    public async Task<IActionResult> Index()
    {
        return View(await _randevuServisi.KullaniciRandevulariAsync(KullaniciId));
    }

    // Randevu detayı ve muayene notu. Başkasının randevu id'si yazılırsa servis null döner -> 404.
    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id, KullaniciId);
        if (randevu == null)
            return NotFound();

        var not = await _notServisi.GetirAsync(id, KullaniciId);
        return View(new RandevuDetayViewModel { Randevu = randevu, Not = not });
    }

    // İptal: yalnızca hayvanın sahibi, bekleyen veya onaylanmış ve saati gelmemiş randevuda (kurallar serviste).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId);
        if (sonuc.Basarili)
            TempData["Mesaj"] = "Randevu iptal edildi.";
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // Hayvan ve hizmet adresten önceden seçilebilir: /Randevu/Al?evcilHayvanId=3&hizmetId=1
    [HttpGet]
    public async Task<IActionResult> Al(int? evcilHayvanId, int? hizmetId)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = DateOnly.FromDateTime(DateTime.Now)
        };
        await ListeleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al([Bind("EvcilHayvanId,HizmetId,VeterinerId,Tarih,Saat")] RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var istek = new RandevuOlusturDto(model.EvcilHayvanId!.Value, model.HizmetId!.Value,
                model.VeterinerId!.Value, model.Tarih!.Value.ToDateTime(model.Saat!.Value));

            var sonuc = await _randevuServisi.OlusturAsync(istek, KullaniciId);
            if (sonuc.Basarili)
            {
                var randevu = await _randevuServisi.GetirAsync(sonuc.Id!.Value, KullaniciId);
                TempData["Mesaj"] = $"{randevu!.HayvanAdi} için {randevu.Baslangic:dd.MM.yyyy HH:mm} tarihinde " +
                    $"{randevu.VeterinerAdi} ile {randevu.HizmetAdi} randevusu oluşturuldu. Onay bekliyor.";
                return RedirectToAction(nameof(Index));
            }

            // Çakışma uyarısı: servis nedeni söyler (ör. "Veterinerin bu saatlerle çakışan başka bir randevusu var.").
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await ListeleriDoldurAsync(model);
        return View(model);
    }

    // Formdaki "Uygun saatler" listesi için JSON: /Randevu/UygunSaatler?hizmetId=1&tarih=2026-12-15&veterinerId=2
    // veterinerId boşsa hizmeti veren bütün hekimlerin boş saatleri döner.
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int? veterinerId)
    {
        var saatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);
        return Json(saatler.Select(s => new
        {
            s.VeterinerId,
            s.VeterinerAdi,
            Saat = s.Baslangic.ToString("HH:mm"),
            Bitis = s.Bitis.ToString("HH:mm")
        }));
    }

    private async Task ListeleriDoldurAsync(RandevuAlViewModel model)
    {
        model.Hayvanlar = await _hayvanServisi.KullaniciHayvanlariAsync(KullaniciId);
        model.Veterinerler = await _veterinerServisi.ListeleAsync();

        // Yalnızca en az bir hekimin verdiği hizmetler listelenir; diğerlerine randevu alınamaz.
        var hizmetler = await _hizmetServisi.ListeleAsync();
        model.Hizmetler = hizmetler
            .Where(h => model.Veterinerler.Any(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == h.Id)))
            .ToList();
    }
}
