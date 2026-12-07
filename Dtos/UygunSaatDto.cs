namespace VeterinerKlinik.Dtos;

// Seçilen hizmet için boş olan bir randevu saati: hangi hekimde, ne zaman başlar, ne zaman biter.
public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);
