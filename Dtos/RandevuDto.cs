using VeterinerKlinik.Models;

namespace VeterinerKlinik.Dtos;

// Randevu listelerinde kullanılan tek tip: üyenin "Randevularım" sayfası, veteriner paneli,
// Admin listesi ve API aynı alanları alır. Hayvan, sahip, hizmet ve hekim adları hazır gelir.
// DurumAdi ekranda gösterilecek Türkçe karşılıktır (ör. "Onay bekliyor").
public record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string HayvanAdi,
    string SahipAdi,
    int HizmetId,
    string HizmetAdi,
    int VeterinerId,
    string VeterinerAdi,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    RandevuDurumu Durum,
    string DurumAdi,
    string? RedNedeni,
    bool MuayeneNotuVar,
    DateTime OlusturmaTarihi);
