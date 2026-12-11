using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// MCP araçları: kullanıcının hayvanlarının aşı takvimi ve randevu oluşturma.
// Giriş yapan kullanıcı Bearer anahtarından gelir (ClaimsPrincipal); araçlar yalnızca onun verisiyle çalışır.
// İş kuralı yok: sahiplik, aşı takvimi ve randevu kuralları MVC ve API ile aynı servislerde.
[McpServerToolType]
public class HayvanAraclari
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının adı verilen hayvanının aşı geçmişini ve yaklaşan aşılarını (sonraki doz tarihleri) listeler. " +
                 "Örnek soru: \"Pamuk'un bir sonraki aşısı ne zaman?\"")]
    public static async Task<string> AsiTakvimi(
        ClaimsPrincipal kullanici,
        IEvcilHayvanService hayvanServisi,
        IAsiService asiServisi,
        [Description("Hayvanın adı, ör. \"Pamuk\". Büyük/küçük harf önemli değil.")] string hayvanAdi)
    {
        var kullaniciId = KullaniciIdAl(kullanici);
        var hayvan = await HayvaniBulAsync(hayvanServisi, hayvanAdi, kullaniciId);

        // Hayvan kullanıcıya ait olduğu için takvim null dönmez.
        var takvim = (await asiServisi.TakvimGetirAsync(hayvan.Id, kullaniciId))!;
        if (takvim.Gecmis.Count == 0)
            return $"{takvim.HayvanAdi} için kayıtlı aşı yok.";

        var bugun = DateOnly.FromDateTime(DateTime.Now);
        var metin = new StringBuilder($"{takvim.HayvanAdi} için aşı takvimi:\n");

        metin.Append("Yaklaşan aşılar:\n");
        if (takvim.Yaklasan.Count == 0)
            metin.Append("- Planlanmış sonraki doz yok.\n");
        foreach (var y in takvim.Yaklasan)
        {
            string durum = y.Gecikti
                ? $"{bugun.DayNumber - y.Tarih.DayNumber} gün gecikti"
                : $"{y.Tarih.DayNumber - bugun.DayNumber} gün sonra";
            metin.Append($"- {y.AsiAdi}: {Tarih(y.Tarih)} ({durum})\n");
        }

        metin.Append("Geçmiş aşılar (en yeni üstte):\n");
        foreach (var a in takvim.Gecmis)
        {
            metin.Append($"- {a.AsiAdi}: {Tarih(a.YapildigiTarih)}");
            if (a.SonrakiDozTarihi != null)
                metin.Append($" (sonraki doz {Tarih(a.SonrakiDozTarihi.Value)})");
            metin.Append('\n');
        }
        return metin.ToString().TrimEnd();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Kullanıcının hayvanı için randevu oluşturur; randevu \"Onay bekliyor\" durumunda açılır. " +
                 "Önce uygun_saatler aracıyla boş saat ve hekim numarası öğrenilmelidir. " +
                 "Randevular yalnızca :00 veya :30'da başlar (ör. 10:00, 10:30). " +
                 "Saat uygun değilse (çakışma, müsaitlik dışı, geçmiş saat) nedeni döner ve randevu oluşmaz.")]
    public static async Task<string> RandevuOlustur(
        ClaimsPrincipal kullanici,
        IEvcilHayvanService hayvanServisi,
        IHizmetService hizmetServisi,
        IRandevuService randevuServisi,
        [Description("Hayvanın adı, ör. \"Pamuk\". Büyük/küçük harf önemli değil.")] string hayvanAdi,
        [Description("Hizmet adı, ör. \"Muayene\", \"Aşı\". Büyük/küçük harf önemli değil.")] string hizmet,
        [Description("Hekim numarası; uygun_saatler aracının sonucunda \"hekim no\" olarak yazar.")] int veterinerId,
        [Description("Gün: \"2026-12-15\" veya \"15.12.2026\" biçiminde; \"bugün\" ve \"yarın\" da yazılabilir.")] string tarih,
        [Description("Başlangıç saati, ör. \"10:00\" veya \"14:30\".")] string saat)
    {
        var kullaniciId = KullaniciIdAl(kullanici);
        var hayvan = await HayvaniBulAsync(hayvanServisi, hayvanAdi, kullaniciId);

        var bulunanHizmet = await hizmetServisi.AdlaGetirAsync(hizmet);
        if (bulunanHizmet == null)
        {
            var adlar = (await hizmetServisi.ListeleAsync()).Select(h => h.Ad);
            throw new McpException($"\"{hizmet}\" adında bir hizmet bulunamadı. Hizmetler: {string.Join(", ", adlar)}.");
        }

        var gun = KlinikAraclari.TarihiOku(tarih);
        if (!TimeOnly.TryParseExact((saat ?? string.Empty).Trim(), new[] { "HH:mm", "H:mm" }, Turkce,
                DateTimeStyles.None, out var baslangicSaati))
            throw new McpException($"\"{saat}\" bir saat olarak okunamadı. Örnek: 10:00 veya 14:30.");

        // Kurallar (sahiplik, hekimin hizmeti, müsaitlik, çakışma, yarım saat, geçmiş saat) serviste.
        var istek = new RandevuOlusturDto(hayvan.Id, bulunanHizmet.Id, veterinerId, gun.ToDateTime(baslangicSaati));
        var sonuc = await randevuServisi.OlusturAsync(istek, kullaniciId);
        if (!sonuc.Basarili)
            throw new McpException($"Randevu oluşturulamadı: {sonuc.Hata}");

        var r = (await randevuServisi.GetirAsync(sonuc.Id!.Value, kullaniciId))!;
        return $"Randevu oluşturuldu (randevu no {r.Id}): {r.HayvanAdi}, {r.HizmetAdi}, {r.VeterinerAdi}, " +
               $"{r.Baslangic.ToString("dd.MM.yyyy dddd HH:mm", Turkce)}–{r.Bitis:HH:mm} ({r.SureDakika} dakika, " +
               $"{r.Ucret.ToString("0.##", Turkce)} TL). Durum: {r.DurumAdi}; veteriner veya Admin onaylayınca kesinleşir.";
    }

    // Bearer anahtarıyla doğrulanan kullanıcının id'si. Uç yetkilendirme istediği için normalde hep doludur.
    private static string KullaniciIdAl(ClaimsPrincipal kullanici)
    {
        return kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new McpException("Kimlik doğrulanamadı.");
    }

    // Hayvan yalnızca kullanıcının kendi hayvanları arasında, Türkçe büyük/küçük harf duyarsız aranır.
    private static async Task<Models.EvcilHayvan> HayvaniBulAsync(IEvcilHayvanService hayvanServisi,
        string hayvanAdi, string kullaniciId)
    {
        var hayvan = await hayvanServisi.AdlaGetirAsync(hayvanAdi ?? string.Empty, kullaniciId);
        if (hayvan != null)
            return hayvan;

        var adlar = (await hayvanServisi.KullaniciHayvanlariAsync(kullaniciId)).Select(h => h.Ad).ToList();
        throw new McpException(adlar.Count == 0
            ? "Kayıtlı hayvanınız yok."
            : $"\"{hayvanAdi}\" adında bir hayvanınız yok. Hayvanlarınız: {string.Join(", ", adlar)}.");
    }

    private static string Tarih(DateOnly t) => t.ToString("dd.MM.yyyy", Turkce);
}
