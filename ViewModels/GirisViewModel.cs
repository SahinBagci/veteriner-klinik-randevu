using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Giriş formu.
public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = string.Empty;

    // İşaretlenirse çerez tarayıcı kapansa da kalır.
    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
}
