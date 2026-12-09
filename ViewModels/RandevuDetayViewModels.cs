using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Dtos;

namespace VeterinerKlinik.ViewModels;

// Üyenin randevu detayı (/Randevu/Detay/5): randevu bilgileri ve varsa muayene notu.
public class RandevuDetayViewModel
{
    public required RandevuDto Randevu { get; set; }
    public MuayeneNotuDto? Not { get; set; }
}

// Veteriner panelinde muayene notu formu (/VeterinerPaneli/Not/5).
public class MuayeneNotuFormViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Not boş olamaz.")]
    [StringLength(2000, ErrorMessage = "Not en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string Notlar { get; set; } = string.Empty;

    // Formun üstündeki randevu özeti; formdan gelmez.
    public RandevuDto? Randevu { get; set; }

    // Kayıtlı not var mı (Sil düğmesi ve başlık için).
    public bool NotVar { get; set; }

    // Admin notu yalnızca görür; yazma ve silme randevunun veterinerine ait.
    public bool SadeceGoruntule { get; set; }
}
