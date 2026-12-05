namespace VeterinerKlinik.Dtos;

// Hayvan listesinde gösterilen alanlar. Entity yerine DTO: sahibin bilgileri, aşı ve randevu
// listeleri gibi gereksiz alanlar dışarı verilmez. API ve MCP de aynı DTO'yu kullanır.
public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo);
