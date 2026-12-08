using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Veteriner hekimler: bilgileri, giriş hesabı, uzmanlıkları, verebildiği hizmetler ve müsaitlik saatleri.
public interface IVeterinerService
{
    Task<List<Veteriner>> ListeleAsync();                   // klinik, hesap, uzmanlık ve hizmetleriyle
    Task<Veteriner?> GetirAsync(int id);                    // + müsaitlik saatleri
    Task<List<VeterinerDto>> DtoListesiAsync();             // API için: uzmanlık ve hizmet adlarıyla

    // Veteriner eklenirken Veteriner rolünde bir giriş hesabı da açılır.
    Task<IslemSonucu> EkleAsync(Veteriner veteriner, string email, string parola,
        List<int> uzmanlikIdleri, List<int> hizmetIdleri);

    // yeniParola boşsa parola değişmez.
    Task<IslemSonucu> GuncelleAsync(Veteriner veteriner, string email, string? yeniParola,
        List<int> uzmanlikIdleri, List<int> hizmetIdleri);

    // Veteriner silinince giriş hesabı da silinir.
    Task<IslemSonucu> SilAsync(int id);

    Task<IslemSonucu> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik);
    Task<IslemSonucu> MusaitlikSilAsync(int id, int veterinerId);
}
