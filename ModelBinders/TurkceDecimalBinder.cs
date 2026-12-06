using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinik.ModelBinders;

// Formdan gelen ondalık sayıları (ücret, kilo) Türkçe biçime göre okur.
// Varsayılan okuyucu tr-TR'de noktayı binlik ayırıcı sayar ve "450.50" değerini 45050 yapar.
// Bu sınıf yalnızca doğru Türkçe biçimi kabul eder, diğerlerini "sayı girin" hatasıyla reddeder:
//   Geçerli:   4,5   450,50   1250,75   1.250,75
//   Geçersiz:  450.50   4.5   1.25,0
// Kural, tarayıcı tarafındaki wwwroot/js/turkce-sayi.js ile aynıdır; JavaScript kapalı olsa da korur.
public class TurkceDecimalBinder : IModelBinder
{
    // Tam sayı kısmı düz rakamlar (1250) ya da noktayla 3'erli gruplar (1.250); ardından isteğe bağlı virgül ve ondalık.
    private static readonly Regex TurkceSayi = new(@"^-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$");
    private static readonly CultureInfo Turkce = new("tr-TR");

    public Task BindModelAsync(ModelBindingContext baglam)
    {
        var deger = baglam.ValueProvider.GetValue(baglam.ModelName);
        if (deger == ValueProviderResult.None)
            return Task.CompletedTask;   // alan formda hiç yok

        baglam.ModelState.SetModelValue(baglam.ModelName, deger);
        string metin = deger.FirstValue?.Trim() ?? string.Empty;
        string alanAdi = baglam.ModelMetadata.GetDisplayName();

        if (metin.Length == 0)
        {
            // Boş: decimal? ise null, decimal ise zorunlu alan hatası.
            if (baglam.ModelMetadata.IsReferenceOrNullableType)
                baglam.Result = ModelBindingResult.Success(null);
            else
                baglam.ModelState.TryAddModelError(baglam.ModelName, $"{alanAdi} alanı zorunludur.");
            return Task.CompletedTask;
        }

        if (!TurkceSayi.IsMatch(metin) ||
            !decimal.TryParse(metin, NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, Turkce, out var sayi))
        {
            baglam.ModelState.TryAddModelError(baglam.ModelName,
                baglam.ModelMetadata.ModelBindingMessageProvider.ValueMustBeANumberAccessor(alanAdi));
            return Task.CompletedTask;
        }

        baglam.Result = ModelBindingResult.Success(sayi);
        return Task.CompletedTask;
    }
}

// MVC'ye "decimal ve decimal? alanlar için TurkceDecimalBinder'ı kullan" der (Program.cs'te eklenir).
public class TurkceDecimalBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext baglam)
    {
        var tip = Nullable.GetUnderlyingType(baglam.Metadata.ModelType) ?? baglam.Metadata.ModelType;
        return tip == typeof(decimal) ? new TurkceDecimalBinder() : null;
    }
}
