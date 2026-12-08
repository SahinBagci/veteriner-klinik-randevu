using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Services;

// Randevu iş kuralları: müsaitlik ve çakışma kontrolü, uygun saatler, durum değişiklikleri.
// MVC, API ve MCP aynı metotları kullanır. kullaniciId giriş yapan kullanıcının Identity id'sidir;
// her metot yetkiyi kendisi kontrol eder (sahip, ilgili veteriner veya Admin).
public interface IRandevuService
{
    // Üye kendi hayvanı için randevu alır; randevu "Bekliyor" olarak oluşur.
    Task<IslemSonucu> OlusturAsync(RandevuOlusturDto istek, string kullaniciId);

    // Hizmetin o gün boş olan saatleri (30 dakikalık adımlarla). veterinerId verilirse yalnızca o hekim.
    Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);

    // O gün o hizmeti verebilen ve en az bir boş saati olan hekimler, boş saatleriyle (API ve MCP için).
    Task<List<UygunVeterinerDto>> UygunVeterinerleriGetirAsync(int hizmetId, DateOnly tarih);

    Task<List<RandevuDto>> KullaniciRandevulariAsync(string kullaniciId);        // üyenin hayvanlarının randevuları
    Task<List<RandevuDto>> VeterinerRandevulariAsync(string veterinerKullaniciId); // giriş yapan veterinerin randevuları
    Task<List<RandevuDto>> TumuAsync();                                          // Admin için hepsi

    // Sahibi, ilgili veteriner veya Admin görebilir; diğerleri için null.
    Task<RandevuDto?> GetirAsync(int id, string kullaniciId);

    Task<IslemSonucu> OnaylaAsync(int id, string kullaniciId);                   // Admin veya ilgili veteriner
    Task<IslemSonucu> ReddetAsync(int id, string kullaniciId, string? neden);    // Admin veya ilgili veteriner
    Task<IslemSonucu> IptalEtAsync(int id, string kullaniciId);                  // hayvanın sahibi
    Task<IslemSonucu> TamamlaAsync(int id, string kullaniciId);                  // Admin veya ilgili veteriner; saat kontrolü yok

    // Admin randevu ekranı için. Düzenleme oluşturmadaki kurallardan yeniden geçer
    // (çakışma hesabında randevunun kendisi sayılmaz); sahiplik değil Admin rolü kontrol edilir.
    Task<IslemSonucu> GuncelleAsync(int id, RandevuOlusturDto istek, string kullaniciId);
    Task<IslemSonucu> SilAsync(int id, string kullaniciId);                      // yalnızca Admin
}
