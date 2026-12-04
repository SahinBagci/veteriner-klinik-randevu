using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    // Veterinerin giriş yaptığı Identity hesabı (Veteriner rolünde).
    // Admin veteriner eklerken hesap da açılır ve buraya bağlanır.
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Çoka çok ilişkiler: uzmanlık alanları ve verebildiği hizmetler.
    public List<VeterinerUzmanlik> VeterinerUzmanliklari { get; set; } = new();
    public List<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new();

    // Randevu alınabilecek saat aralıkları.
    public List<VeterinerMusaitlik> Musaitlikler { get; set; } = new();

    public List<Randevu> Randevular { get; set; } = new();
}
