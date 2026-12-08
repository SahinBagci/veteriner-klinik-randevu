using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// REST API: hekimler.
// Bu iki uç kişiye özel veri döndürmediği için girişsiz çağrılabilir (randevu almadan önce hekimlere bakılır).
// [ApiController]: hatalı parametrede otomatik 400 döner; cevaplar JSON'dur.
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerController : ControllerBase
{
    private readonly IVeterinerService _veterinerServisi;
    private readonly IHizmetService _hizmetServisi;
    private readonly IRandevuService _randevuServisi;

    public VeterinerlerController(IVeterinerService veterinerServisi, IHizmetService hizmetServisi,
        IRandevuService randevuServisi)
    {
        _veterinerServisi = veterinerServisi;
        _hizmetServisi = hizmetServisi;
        _randevuServisi = randevuServisi;
    }

    // GET /api/veterinerler -> 200: bütün hekimler, uzmanlık ve hizmetleriyle.
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele()
    {
        return Ok(await _veterinerServisi.DtoListesiAsync());
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15
    // 200: o gün o hizmeti verebilen ve boş saati olan hekimler (yoksa boş liste)
    // 400: parametre eksik/hatalı ya da tarih geçmişte veya çok ileride
    // 404: hizmet yok
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun(int? hizmetId, DateOnly? tarih)
    {
        if (hizmetId == null || tarih == null)
            return BadRequest(new ApiHataDto("hizmetId ve tarih zorunludur. Örnek: /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15"));

        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (tarih < bugun)
            return BadRequest(new ApiHataDto("Geçmiş bir tarih için uygun hekim aranamaz."));
        if (tarih > bugun.AddDays(RandevuService.EnUzakGun))
            return BadRequest(new ApiHataDto($"En fazla {RandevuService.EnUzakGun} gün sonrası için arama yapılabilir."));

        if (await _hizmetServisi.GetirAsync(hizmetId.Value) == null)
            return NotFound(new ApiHataDto("Hizmet bulunamadı."));

        return Ok(await _randevuServisi.UygunVeterinerleriGetirAsync(hizmetId.Value, tarih.Value));
    }
}
