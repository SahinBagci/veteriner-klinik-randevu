using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Services;

// Admin paneli ana sayfasındaki özet sayılar.
public interface IOzetService
{
    Task<YonetimOzetiDto> GetirAsync();
}
