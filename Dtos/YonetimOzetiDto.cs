namespace VeterinerKlinik.Dtos;

// Admin ana sayfasındaki sayılar.
public record YonetimOzetiDto(
    int UyeSayisi,
    int VeterinerSayisi,
    int HayvanSayisi,
    int BekleyenRandevuSayisi,
    int BugunkuRandevuSayisi,
    int ToplamRandevuSayisi);
