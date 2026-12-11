using System.ComponentModel;
using System.Globalization;
using System.Text;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// MCP araçları: klinik hizmetleri ve uygun randevu saatleri.
// Araçlar iş kuralı yazmaz; MVC ve REST API'nin kullandığı servisleri çağırır.
// Servisler araç metoduna parametre olarak verilir (SDK bunları DI'dan alır).
// Hata durumunda McpException fırlatılır; SDK mesajı araç sonucunda hata olarak istemciye iletir.
[McpServerToolType]
public class KlinikAraclari
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Klinikte verilen hizmetleri süresi, ücreti ve o hizmeti veren hekimlerle listeler. " +
                 "Randevu almadan önce hizmet adını öğrenmek için kullanılır.")]
    public static async Task<string> Hizmetler(IHizmetService hizmetServisi, IVeterinerService veterinerServisi)
    {
        var hizmetler = await hizmetServisi.ListeleAsync();
        if (hizmetler.Count == 0)
            return "Klinikte tanımlı hizmet yok.";

        var hekimler = await veterinerServisi.DtoListesiAsync();
        var metin = new StringBuilder("Klinik hizmetleri:\n");
        foreach (var h in hizmetler)
        {
            var verenler = hekimler.Where(v => v.Hizmetler.Any(x => x.Id == h.Id)).Select(v => v.AdSoyad).ToList();
            metin.Append($"- {h.Ad}: {h.SureDakika} dakika, {h.Ucret.ToString("0.##", Turkce)} TL");
            metin.Append(verenler.Count > 0 ? $" (hekimler: {string.Join(", ", verenler)})" : " (şu an bu hizmeti veren hekim yok)");
            if (!string.IsNullOrWhiteSpace(h.Aciklama))
                metin.Append($" — {h.Aciklama}");
            metin.Append('\n');
        }
        return metin.ToString().TrimEnd();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen gün, seçilen hizmet için boş randevu saatlerini hekim hekim listeler. " +
                 "Randevular yalnızca :00 veya :30'da başlar (ör. 10:00, 10:30). " +
                 "En fazla 90 gün sonrası sorgulanabilir.")]
    public static async Task<string> UygunSaatler(
        IHizmetService hizmetServisi,
        IRandevuService randevuServisi,
        [Description("Hizmet adı, ör. \"Muayene\", \"Aşı\", \"Kısırlaştırma\". Büyük/küçük harf önemli değil.")] string hizmet,
        [Description("Gün: \"2026-12-15\" veya \"15.12.2026\" biçiminde; \"bugün\" ve \"yarın\" da yazılabilir.")] string tarih,
        [Description("İsteğe bağlı: yalnızca bu hekimin saatleri, ör. \"Ayşe Yılmaz\".")] string? veteriner = null)
    {
        var bulunan = await hizmetServisi.AdlaGetirAsync(hizmet);
        if (bulunan == null)
        {
            var adlar = (await hizmetServisi.ListeleAsync()).Select(h => h.Ad);
            throw new McpException($"\"{hizmet}\" adında bir hizmet bulunamadı. Hizmetler: {string.Join(", ", adlar)}.");
        }

        var gun = TarihiOku(tarih);
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (gun < bugun)
            throw new McpException("Geçmiş bir gün için uygun saat aranamaz.");
        if (gun > bugun.AddDays(RandevuService.EnUzakGun))
            throw new McpException($"En fazla {RandevuService.EnUzakGun} gün sonrası için randevu alınabilir.");

        var hekimler = await randevuServisi.UygunVeterinerleriGetirAsync(bulunan.Id, gun);
        if (!string.IsNullOrWhiteSpace(veteriner))
        {
            var aranan = veteriner.Trim().ToLower(Turkce);
            hekimler = hekimler.Where(v => v.AdSoyad.ToLower(Turkce).Contains(aranan)).ToList();
        }

        var baslik = $"{gun.ToString("dd.MM.yyyy dddd", Turkce)}, {bulunan.Ad} ({bulunan.SureDakika} dakika, {bulunan.Ucret.ToString("0.##", Turkce)} TL)";
        if (hekimler.Count == 0)
            return $"{baslik}: uygun saat yok" + (string.IsNullOrWhiteSpace(veteriner) ? "." : $" (\"{veteriner}\" için).") +
                   " Başka bir gün deneyebilirsiniz.";

        var metin = new StringBuilder($"{baslik} için uygun saatler:\n");
        foreach (var v in hekimler)
            metin.Append($"- {v.AdSoyad} (hekim no {v.Id}): {string.Join(", ", v.UygunSaatler)}\n");
        return metin.ToString().TrimEnd();
    }

    // "2026-12-15", "15.12.2026", "bugün", "yarın" kabul edilir. HayvanAraclari (randevu_olustur) da kullanır.
    internal static DateOnly TarihiOku(string tarih)
    {
        var metin = (tarih ?? string.Empty).Trim().ToLower(Turkce);
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (metin is "bugün" or "bugun")
            return bugun;
        if (metin is "yarın" or "yarin")
            return bugun.AddDays(1);
        if (DateOnly.TryParseExact(metin, new[] { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" }, Turkce, DateTimeStyles.None, out var gun))
            return gun;
        throw new McpException($"\"{tarih}\" bir tarih olarak okunamadı. Örnek: 2026-12-15 veya 15.12.2026.");
    }
}
