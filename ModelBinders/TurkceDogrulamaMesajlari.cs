using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VeterinerKlinik.ModelBinders;

// Modellerde mesajı yazılmamış doğrulama özniteliklerine Türkçe mesaj verir.
// Örnek: [StringLength(50)] -> "Adı en fazla 50 karakter olabilir." ({0} alanın görünen adıdır).
// Mesajı elle yazılmış öznitelikler (ErrorMessage dolu) değiştirilmez.
public class TurkceDogrulamaMesajlari : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var oznitelik in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (!string.IsNullOrEmpty(oznitelik.ErrorMessage) || oznitelik.ErrorMessageResourceType != null)
                continue;

            oznitelik.ErrorMessage = oznitelik switch
            {
                StringLengthAttribute u when u.MinimumLength > 0 => "{0} {2} ile {1} karakter arasında olmalıdır.",
                StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                MaxLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                MinLengthAttribute => "{0} en az {1} karakter olmalıdır.",
                RangeAttribute => "{0} {1} ile {2} arasında olmalıdır.",
                RequiredAttribute => "{0} zorunludur.",
                EmailAddressAttribute => "Geçerli bir e-posta adresi girin.",
                PhoneAttribute => "Geçerli bir telefon numarası girin.",
                CompareAttribute => "{0} ile {1} aynı olmalıdır.",
                _ => oznitelik.ErrorMessage
            };
        }
    }
}
