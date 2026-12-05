namespace VeterinerKlinik.Services;

// Servis metotlarının ortak dönüş tipi.
// Basarili: işlem oldu mu? Hata: olmadıysa kullanıcıya gösterilecek neden. Id: yeni eklenen kaydın id'si.
// MVC hatayı ekranda gösterir, API 400 döner, MCP nedeni metinle söyler.
public record IslemSonucu(bool Basarili, string? Hata = null, int? Id = null)
{
    public static IslemSonucu Tamam(int? id = null) => new(true, null, id);
    public static IslemSonucu Basarisiz(string hata) => new(false, hata);
}
