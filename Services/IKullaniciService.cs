using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.Services;

// Kullanıcı hesapları: Admin listesi, profil ve kişisel MCP anahtarı.
public interface IKullaniciService
{
    Task<List<KullaniciListeDto>> ListeleAsync(string? rol);   // rol boşsa herkes

    // Profil ve anahtar işlemleri yalnızca giriş yapan kullanıcının kendi hesabı içindir.
    Task<ProfilDto?> ProfilGetirAsync(string kullaniciId);
    Task<IslemSonucu> McpAnahtariUretAsync(string kullaniciId);  // varsa eskisi geçersiz olur
    Task<IslemSonucu> McpAnahtariSilAsync(string kullaniciId);
}
