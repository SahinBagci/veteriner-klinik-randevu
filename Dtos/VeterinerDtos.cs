namespace VeterinerKlinik.Dtos;

// GET /api/veterinerler: hekim, kliniği, uzmanlıkları ve verebildiği hizmetler.
// Entity yerine DTO döner: giriş hesabı (e-posta, parola hash'i) ve telefon dışarı verilmez.
public record VeterinerDto(
    int Id,
    string AdSoyad,
    int KlinikId,
    string KlinikAdi,
    List<string> Uzmanliklar,
    List<HizmetOzetDto> Hizmetler);

public record HizmetOzetDto(int Id, string Ad, int SureDakika, decimal Ucret);

// GET /api/veterinerler/uygun: seçilen gün seçilen hizmet için boş saati olan hekim ve boş saatleri ("09:00", "09:30" ...).
public record UygunVeterinerDto(int Id, string AdSoyad, string KlinikAdi, List<string> UygunSaatler);
