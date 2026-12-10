using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// Admin randevu listesi (/Admin/Randevu): bütün randevular, durum filtresiyle.
public class AdminRandevuListeViewModel
{
    public List<RandevuDto> Randevular { get; set; } = new();
    public RandevuDurumu? SeciliDurum { get; set; }
    public Dictionary<RandevuDurumu, int> DurumSayilari { get; set; } = new();
    public int ToplamSayi { get; set; }
}

// Admin randevu düzenleme formu. Hayvan değiştirilmez (randevu sahibine aittir);
// hizmet, veteriner, tarih ve saat değiştirilebilir. Kurallar RandevuService.GuncelleAsync'te.
public class AdminRandevuDuzenleViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Bir hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Bir veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    // Formun üstündeki randevu özeti ve açılır listeler; formdan gelmez.
    public RandevuDto? Randevu { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}
