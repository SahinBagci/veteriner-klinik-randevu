using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Services;

// Admin raporları. Yetki (yalnızca Admin) API controller'ında [Authorize(Roles = Admin)] ile verilir.
public interface IRaporService
{
    // Başlangıç ve bitiş günleri dahil; randevu başlangıç tarihine göre. Randevusu olmayan hizmetler 0 ile listelenir.
    Task<HizmetCiroRaporuDto> HizmetCiroAsync(DateOnly baslangic, DateOnly bitis);
}
