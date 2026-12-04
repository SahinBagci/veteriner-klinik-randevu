using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Veterinerin tamamlanan randevu için yazdığı not.
// Her randevunun en fazla bir notu olur (RandevuId benzersizdir).
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    [Required(ErrorMessage = "Not boş olamaz.")]
    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string Notlar { get; set; } = string.Empty;

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturmaTarihi { get; set; }
}
