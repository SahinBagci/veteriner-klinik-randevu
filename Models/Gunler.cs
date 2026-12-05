using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Models;

// DayOfWeek değerlerini Türkçe göstermek için.
// (Html.GetEnumSelectList İngilizce "Monday" gibi adlar verirdi.)
public static class Gunler
{
    // Hafta pazartesiden başlasın diye sıra elle verilir.
    private static readonly DayOfWeek[] Sira =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Ad(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    // Listelerde pazartesi önce gelsin: Pazartesi=0 ... Pazar=6
    public static int SiraNo(DayOfWeek gun) => Array.IndexOf(Sira, gun);

    // Formdaki gün seçim kutusu için.
    public static List<SelectListItem> SecimListesi() =>
        Sira.Select(g => new SelectListItem(Ad(g), ((int)g).ToString())).ToList();
}
