using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// Veteriner paneli listesi. Veteriner yalnızca kendi randevularını, Admin bütün randevuları görür.
public class VeterinerPaneliViewModel
{
    public List<RandevuDto> Randevular { get; set; } = new();

    // Durum filtresi (?durum=Bekliyor); null ise hepsi.
    public RandevuDurumu? SeciliDurum { get; set; }

    // Filtre düğmelerinde gösterilen, duruma göre randevu sayıları.
    public Dictionary<RandevuDurumu, int> DurumSayilari { get; set; } = new();
    public int ToplamSayi { get; set; }

    public bool AdminMi { get; set; }
}

// Ret formu: red nedeni isteğe bağlı, en fazla 500 karakter (serviste de aynı sınır var).
public class RandevuReddetViewModel
{
    public int Id { get; set; }

    [StringLength(500, ErrorMessage = "Red nedeni en fazla 500 karakter olabilir.")]
    [Display(Name = "Red nedeni")]
    public string? Neden { get; set; }

    // Formun üstünde gösterilen randevu özeti; formdan gelmez.
    public RandevuDto? Randevu { get; set; }
}
