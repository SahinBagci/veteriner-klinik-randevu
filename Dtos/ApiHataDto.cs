namespace VeterinerKlinik.Dtos;

// API'nin 400 ve 404 cevaplarındaki gövde: { "hata": "Hizmet bulunamadı." }
public record ApiHataDto(string Hata);
