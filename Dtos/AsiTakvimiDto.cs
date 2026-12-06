namespace VeterinerKlinik.Dtos;

// Bir hayvanın aşı takvimi. MVC detay sayfası, REST API (/api/hayvanlar/{id}/asilar)
// ve MCP aracı (asi_takvimi) aynı DTO'yu kullanır.
//   Gecmis:   yapılmış tüm aşılar, en yeni önce
//   Yaklasan: her aşının en son kaydındaki sonraki doz tarihi, en yakın önce
//             (tarihi geçmiş olanlar da listelenir; ekranda "gecikti" diye gösterilir)
public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiKaydiDto> Gecmis, List<YaklasanAsiDto> Yaklasan);

public record YaklasanAsiDto(string AsiAdi, DateOnly Tarih, bool Gecikti);
