using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

// Uygulamanın kullanıcısı. IdentityUser'dan miras aldığı için
// Email, UserName, PasswordHash gibi alanlar zaten hazır gelir.
// Biz yalnızca projeye özgü iki alan ekliyoruz.
public class Kullanici : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // REST API ve MCP için kişisel erişim anahtarı.
    // Kullanıcı profil sayfasından üretir; istekte "Authorization: Bearer <anahtar>" olarak gönderilir.
    // Henüz üretilmediyse boştur (null). Benzersizliği ApplicationDbContext'te tanımlanır.
    [StringLength(100)]
    public string? McpAnahtari { get; set; }
}
