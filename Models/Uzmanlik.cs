using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Veteriner hekimin uzmanlık alanı: küçük hayvan, egzotik, cerrahi, dermatoloji vb.
public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık")]
    public string Ad { get; set; } = string.Empty;

    public List<VeterinerUzmanlik> VeterinerUzmanliklari { get; set; } = new();
}
