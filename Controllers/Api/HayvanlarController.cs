using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: giriş yapan kullanıcının hayvanları ve aşı takvimi.
// Sahiplik kontrolü MVC ile aynı serviste; başkasının hayvanı istenirse 404 (kaydın varlığı da belli edilmez).
// Giriş çereziyle veya profil sayfasındaki anahtarla (Authorization: Bearer ...) çağrılır; ikisi de yoksa 401.
[ApiController]
[Route("api/hayvanlar")]
[Authorize(AuthenticationSchemes = McpAnahtarHandler.CerezVeyaAnahtar)]
public class HayvanlarController : ControllerBase
{
    private readonly IEvcilHayvanService _hayvanServisi;
    private readonly IAsiService _asiServisi;

    public HayvanlarController(IEvcilHayvanService hayvanServisi, IAsiService asiServisi)
    {
        _hayvanServisi = hayvanServisi;
        _asiServisi = asiServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /api/hayvanlar -> 200: kullanıcının hayvanları (aşı takvimi için id buradan öğrenilir)
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
    {
        return Ok(await _hayvanServisi.KullaniciHayvanlariAsync(KullaniciId));
    }

    // GET /api/hayvanlar/3/asilar
    // 200: aşı geçmişi (en yeni üstte) ve yaklaşan aşılar (her aşının en son kaydındaki sonraki doz; geciken işaretli)
    // 404: hayvan yok veya başka kullanıcının
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = await _asiServisi.TakvimGetirAsync(id, KullaniciId);
        if (takvim == null)
            return NotFound(new ApiHataDto("Hayvan bulunamadı."));
        return Ok(takvim);
    }
}
