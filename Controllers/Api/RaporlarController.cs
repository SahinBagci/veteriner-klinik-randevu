using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: Admin raporları. Girişsiz istek 401, Admin olmayan 403 alır (Program.cs'teki /api ayarı).
// Giriş çereziyle veya Admin'in anahtarıyla (Authorization: Bearer ...) çağrılır.
[ApiController]
[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = McpAnahtarHandler.CerezVeyaAnahtar, Roles = Roller.Admin)]
public class RaporlarController : ControllerBase
{
    private readonly IRaporService _raporServisi;

    public RaporlarController(IRaporService raporServisi)
    {
        _raporServisi = raporServisi;
    }

    // GET /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
    // 200: hizmet türüne göre randevu sayısı ve ciro (iki gün de dahil)
    // 400: tarih eksik/hatalı ya da bitiş başlangıçtan önce
    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<HizmetCiroRaporuDto>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic == null || bitis == null)
            return BadRequest(new ApiHataDto("baslangic ve bitis zorunludur. Örnek: /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31"));
        if (bitis < baslangic)
            return BadRequest(new ApiHataDto("Bitiş tarihi başlangıç tarihinden önce olamaz."));

        return Ok(await _raporServisi.HizmetCiroAsync(baslangic.Value, bitis.Value));
    }
}
