using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Veteriner ekleme/düzenleme formu. Entity yerine ayrı model: formda giriş hesabının
// e-posta ve parolası ile uzmanlık/hizmet seçimleri var, bunlar Veteriner tablosunda tutulmaz.
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Bir klinik seçin.")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string Telefon { get; set; } = string.Empty;

    // Veterinerin giriş yaparken kullanacağı e-posta.
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256)]
    [Display(Name = "E-posta (giriş için)")]
    public string Email { get; set; } = string.Empty;

    // Eklemede zorunlu (controller kontrol eder); düzenlemede boş bırakılırsa parola değişmez.
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? Parola { get; set; }

    // İşaretlenen onay kutularının değerleri (id listesi).
    public List<int> UzmanlikIdleri { get; set; } = new();
    public List<int> HizmetIdleri { get; set; } = new();
}
