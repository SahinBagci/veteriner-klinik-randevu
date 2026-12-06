using System.Globalization;

namespace VeterinerKlinik.Services;

// Ad karşılaştırmaları için yardımcı. "Aşı", "aşı" ve "AŞI" aynı sayılır.
// SQLite Türkçe harfleri (ı, İ, ş...) doğru küçültemediği için karşılaştırma C# tarafında yapılır.
public static class TurkceMetin
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    public static bool AyniMi(string a, string b) =>
        string.Compare(a.Trim(), b.Trim(), Turkce, CompareOptions.IgnoreCase) == 0;
}
