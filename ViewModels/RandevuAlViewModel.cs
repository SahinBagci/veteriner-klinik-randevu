using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// Randevu alma formu (/Randevu/Al).
// Formdan yalnızca hayvan, hizmet, hekim, tarih ve saat gelir; süre ve ücreti servis hizmetten alır.
// Alanlar boş bırakılabilen (nullable) tiplerdir: seçim yapılmazsa İngilizce hazır mesaj yerine
// buradaki Türkçe [Required] mesajı gösterilir.
public class RandevuAlViewModel
{
    [Required(ErrorMessage = "Bir hayvan seçin.")]
    [Display(Name = "Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Bir hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Bir veteriner seçin ya da listeden uygun bir saat seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    // Açılır listelerin içeriği; formdan gelmez, controller doldurur.
    public List<EvcilHayvanDto> Hayvanlar { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}
