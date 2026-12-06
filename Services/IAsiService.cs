using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Aşı kayıtları. Kaydın sahibi, bağlı olduğu hayvanın sahibidir; her metot kullaniciId ile
// yalnızca o kullanıcının hayvanlarına ait kayıtlar üzerinde çalışır.
public interface IAsiService
{
    Task<AsiTakvimiDto?> TakvimGetirAsync(int evcilHayvanId, string kullaniciId);   // başkasının hayvanıysa null
    Task<AsiKaydi?> GetirAsync(int id, string kullaniciId);                         // hayvanıyla birlikte
    Task<IslemSonucu> EkleAsync(AsiKaydi kayit, string kullaniciId);
    Task<IslemSonucu> GuncelleAsync(AsiKaydi kayit, string kullaniciId);
    Task<IslemSonucu> SilAsync(int id, string kullaniciId);
}
