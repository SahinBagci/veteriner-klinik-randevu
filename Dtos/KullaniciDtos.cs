namespace VeterinerKlinik.Dtos;

// Admin kullanıcı listesindeki bir satır. Parola hash'i gibi Identity alanları dışarı verilmez;
// MCP anahtarının kendisi değil, yalnızca var olup olmadığı gösterilir.
public record KullaniciListeDto(
    string Id,
    string AdSoyad,
    string Email,
    List<string> Roller,
    int HayvanSayisi,
    bool McpAnahtariVar);

// Kullanıcının kendi profil sayfası. Anahtar yalnızca sahibine gösterilir.
public record ProfilDto(string AdSoyad, string Email, List<string> Roller, string? McpAnahtari);
