namespace VeterinerKlinik.Models;

// Veteriner ile Uzmanlik arasındaki çoka çok ilişkinin ara tablosu.
// Bir veterinerin birden fazla uzmanlığı, bir uzmanlığın birden fazla veterineri olabilir.
// Birincil anahtar iki alanın birleşimidir (ApplicationDbContext'te tanımlı).
public class VeterinerUzmanlik
{
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int UzmanlikId { get; set; }
    public Uzmanlik? Uzmanlik { get; set; }
}
