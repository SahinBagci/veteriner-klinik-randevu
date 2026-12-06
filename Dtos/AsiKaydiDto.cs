namespace VeterinerKlinik.Dtos;

// Tek bir aşı kaydı. Hayvan ve sahip bilgisi taşımaz.
public record AsiKaydiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);
