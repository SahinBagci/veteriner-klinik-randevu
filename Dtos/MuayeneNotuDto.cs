namespace VeterinerKlinik.Dtos;

// Randevunun muayene notu: hayvan sahibi Randevularım'da, veteriner panelde görür.
public record MuayeneNotuDto(int Id, int RandevuId, string Notlar, DateTime OlusturmaTarihi);
