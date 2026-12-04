namespace VeterinerKlinik.Models;

// Veteriner ile Hizmet arasındaki çoka çok ilişkinin ara tablosu:
// hekimin verebildiği hizmetler. Randevu alırken yalnızca o hizmeti veren hekimler listelenir.
// Birincil anahtar iki alanın birleşimidir (ApplicationDbContext'te tanımlı).
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
}
