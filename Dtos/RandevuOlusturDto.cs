namespace VeterinerKlinik.Dtos;

// Yeni randevu isteği. Süre, ücret ve bitiş saati istemciden alınmaz; servis hizmetten hesaplar.
public record RandevuOlusturDto(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic);
