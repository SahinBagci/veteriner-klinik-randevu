using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    // Bitis = Baslangic + SureDakika. Çakışma kontrolünü kolaylaştırmak için ayrıca saklanır.
    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    // Süre ve ücret randevu oluşturulurken Hizmet'ten kopyalanır.
    // Hizmetin fiyatı sonradan değişse bile eski randevunun ücreti bozulmaz.
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturmaTarihi { get; set; }

    // Randevu reddedilirse nedeni (isteğe bağlı).
    [StringLength(500)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    // Tamamlanan randevuya veteriner tek bir muayene notu yazar (bire bir).
    public MuayeneNotu? MuayeneNotu { get; set; }
}
