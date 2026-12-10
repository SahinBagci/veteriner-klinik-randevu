namespace VeterinerKlinik.Dtos;

// GET /api/raporlar/hizmet-ciro: seçilen tarih aralığında hizmet türüne göre randevu sayısı ve ciro.
public record HizmetCiroRaporuDto(
    DateOnly Baslangic,
    DateOnly Bitis,
    int ToplamRandevu,
    int ToplamTamamlanan,
    decimal ToplamCiro,
    List<HizmetCiroDto> Hizmetler);

// RandevuSayisi: iptal edilen ve reddedilenler hariç (bekleyen, onaylanan, tamamlanan).
// Ciro: yalnızca tamamlanan randevuların ücreti; randevu alınırken kaydedilen ücret kullanılır,
// hizmetin ücreti sonradan değişse de eski randevuların cirosu değişmez.
public record HizmetCiroDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);
