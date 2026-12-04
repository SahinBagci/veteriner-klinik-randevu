namespace VeterinerKlinik.Models;

// Uygulamadaki üç rolün adı. Rol adını her yerde elle yazmak yerine
// bu sabitleri kullanırız; böylece yazım hatası yapma ihtimali kalmaz.
// Örnek: [Authorize(Roles = Roller.Admin)]
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
