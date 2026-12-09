using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Services;

// Muayene notu: tamamlanan randevu için ilgili veteriner yazar, hayvan sahibi okur.
public interface IMuayeneNotuService
{
    // Hayvan sahibi, ilgili veteriner veya Admin görebilir; diğerleri ya da not yoksa null.
    Task<MuayeneNotuDto?> GetirAsync(int randevuId, string kullaniciId);

    // Not yoksa eklenir, varsa güncellenir. Yalnızca ilgili veteriner, yalnızca tamamlanmış randevuda.
    Task<IslemSonucu> KaydetAsync(int randevuId, string notlar, string kullaniciId);

    // Yalnızca ilgili veteriner.
    Task<IslemSonucu> SilAsync(int randevuId, string kullaniciId);
}
