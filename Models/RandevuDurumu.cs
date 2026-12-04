namespace VeterinerKlinik.Models;

// Bir randevunun bulunabileceği durumlar.
// Randevu "Bekliyor" olarak oluşur; Admin veya ilgili veteriner onaylar ya da reddeder.
// Onaylanan randevu muayeneden sonra "Tamamlandi" olur. Sahip iptal ederse "IptalEdildi".
public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi,
    IptalEdildi
}
