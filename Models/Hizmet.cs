using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Klinikte verilen hizmet: muayene, aşı, kısırlaştırma, diş temizliği, tıraş/bakım vb.
// Süre randevu çakışma hesabında, ücret ciro raporunda kullanılır.
public class Hizmet
{
    public int Id { get; set; }

    // [Required] mesajı açıkça verilir; verilmezse sayısal alanlarda İngilizce "The ... field is required." çıkar.
    [Required(ErrorMessage = "Bir klinik seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480,ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Bu hizmeti verebilen veterinerler (çoka çok, VeterinerHizmet tablosu üzerinden).
    public List<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new();
}
