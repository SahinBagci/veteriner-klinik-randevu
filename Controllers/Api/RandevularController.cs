using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: randevu oluşturma. Kurallar (sahiplik, müsaitlik, çakışma) MVC ile aynı RandevuService'te.
// Giriş çereziyle veya profil sayfasındaki anahtarla (Authorization: Bearer ...) çağrılır; ikisi de yoksa 401.
[ApiController]
[Route("api/randevular")]
[Authorize(AuthenticationSchemes = McpAnahtarHandler.CerezVeyaAnahtar)]
public class RandevularController : ControllerBase
{
    private readonly IRandevuService _randevuServisi;

    public RandevularController(IRandevuService randevuServisi)
    {
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // POST /api/randevular
    // Gövde: { "evcilHayvanId": 3, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-15T10:00:00" }
    // 201: randevu "Bekliyor" durumunda oluşur; Location başlığı GET /api/randevular/{id} adresidir
    // 400: kural ihlali (çakışma, müsaitlik, geçmiş saat, başkasının hayvanı ...) nedeniyle
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // Saat dilimiyle gelen zaman ("...Z" veya "+03:00") klinik saatine çevrilir.
        if (istek.Baslangic.Kind == DateTimeKind.Utc)
            istek = istek with { Baslangic = istek.Baslangic.ToLocalTime() };

        var sonuc = await _randevuServisi.OlusturAsync(istek, KullaniciId);
        if (!sonuc.Basarili)
            return BadRequest(new ApiHataDto(sonuc.Hata!));

        var randevu = await _randevuServisi.GetirAsync(sonuc.Id!.Value, KullaniciId);
        return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, randevu);
    }

    // GET /api/randevular/5 -> 200 randevu; başkasının randevusu veya olmayan id -> 404
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevuServisi.GetirAsync(id, KullaniciId);
        if (randevu == null)
            return NotFound(new ApiHataDto("Randevu bulunamadı."));
        return Ok(randevu);
    }
}
