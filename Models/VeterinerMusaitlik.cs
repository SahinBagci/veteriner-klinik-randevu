using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Veterinerin haftanın bir gününde randevu kabul ettiği saat aralığı.
// Randevu yalnızca bu aralıkların tamamen içine alınabilir.
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }
}
