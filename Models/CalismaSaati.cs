using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Kliniğin haftanın bir gününde açık olduğu saat aralığı.
// Örnek: Pazartesi 09:00 - 18:00
public class CalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly Bitis { get; set; }
}
