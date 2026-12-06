using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Veteriner uzmanlık alanları (küçük hayvan, egzotik, cerrahi, dermatoloji vb.).
public interface IUzmanlikService
{
    Task<List<Uzmanlik>> ListeleAsync();                    // veterinerleriyle birlikte
    Task<Uzmanlik?> GetirAsync(int id);
    Task<IslemSonucu> EkleAsync(Uzmanlik uzmanlik);
    Task<IslemSonucu> GuncelleAsync(Uzmanlik uzmanlik);
    Task<IslemSonucu> SilAsync(int id);
}
