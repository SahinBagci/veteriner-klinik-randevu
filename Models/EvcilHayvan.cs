using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    // Hayvanın sahibi olan kullanıcı. Sahiplik kontrolü bu alana göre yapılır.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    // [Required] mesajı açıkça verilir; verilmezse tarih ve sayı alanlarında İngilizce "The ... field is required." çıkar.
    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    // Sınırlar "0.01" diye noktayla yazılır ve kültürden bağımsız okunur (ParseLimitsInInvariantCulture);
    // kullanıcı formda yine "4,5" gibi virgülle girer.
    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(typeof(decimal), "0.01", "1000", ErrorMessage = "Kilo 0,01 ile 1000 arasında olmalıdır.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // Fotoğraf isteğe bağlı; dosya wwwroot/uploads altına kaydedilir, burada yolu tutulur.
    [StringLength(260)]
    public string? FotografYolu { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
