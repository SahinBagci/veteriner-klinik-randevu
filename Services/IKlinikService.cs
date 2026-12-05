using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Klinik ve kliniğin çalışma saatleriyle ilgili iş kuralları.
public interface IKlinikService
{
    Task<List<Klinik>> ListeleAsync();
    Task<Klinik?> GetirAsync(int id);                       // çalışma saatleriyle birlikte
    Task<IslemSonucu> EkleAsync(Klinik klinik);
    Task<IslemSonucu> GuncelleAsync(Klinik klinik);
    Task<IslemSonucu> SilAsync(int id);

    Task<IslemSonucu> CalismaSaatiEkleAsync(CalismaSaati saat);
    Task<IslemSonucu> CalismaSaatiSilAsync(int id, int klinikId);
}
