using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Kayıt formu. Kullanici entity'si yerine ayrı model: formda parola tekrarı gibi
// veritabanına yazılmayan alanlar var, entity'nin diğer alanları da formdan gelmemeli.
public class KayitViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    // Alt sınır Program.cs'teki Identity parola kuralıyla aynı (en az 3 karakter).
    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola tekrarı zorunludur.")]
    [Compare(nameof(Parola), ErrorMessage = "Parolalar eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola (Tekrar)")]
    public string ParolaTekrar { get; set; } = string.Empty;
}
