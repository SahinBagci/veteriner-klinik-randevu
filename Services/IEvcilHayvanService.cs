using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Evcil hayvan iş kuralları. Her metot kullaniciId alır ve yalnızca o kullanıcının
// hayvanları üzerinde çalışır (sahiplik kontrolü).
public interface IEvcilHayvanService
{
    Task<List<EvcilHayvanDto>> KullaniciHayvanlariAsync(string kullaniciId);
    Task<EvcilHayvan?> GetirAsync(int id, string kullaniciId);          // başkasınınsa null
    Task<EvcilHayvan?> AdlaGetirAsync(string ad, string kullaniciId);   // MCP için
    Task<IslemSonucu> EkleAsync(EvcilHayvan hayvan, string kullaniciId);
    Task<IslemSonucu> GuncelleAsync(EvcilHayvan hayvan, string kullaniciId);
    Task<IslemSonucu> SilAsync(int id, string kullaniciId);
}
