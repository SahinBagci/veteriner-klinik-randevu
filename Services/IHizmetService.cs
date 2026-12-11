using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Klinikte verilen hizmetlerle (süre ve ücret) ilgili iş kuralları.
public interface IHizmetService
{
    Task<List<Hizmet>> ListeleAsync();                      // kliniğiyle birlikte
    Task<Hizmet?> GetirAsync(int id);
    Task<Hizmet?> AdlaGetirAsync(string ad);                // MCP için: "muayene", "AŞI", "kısır" gibi yazımlar
    Task<IslemSonucu> EkleAsync(Hizmet hizmet);
    Task<IslemSonucu> GuncelleAsync(Hizmet hizmet);
    Task<IslemSonucu> SilAsync(int id);
}
