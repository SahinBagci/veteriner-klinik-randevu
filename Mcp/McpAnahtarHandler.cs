using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Mcp;

// "Authorization: Bearer <anahtar>" başlığıyla gelen isteği, anahtarın sahibi olan kullanıcı olarak tanır.
// Anahtar kullanıcının profil sayfasında üretilir (Kullanici.McpAnahtari). MCP Inspector, curl gibi
// tarayıcı dışı istemciler çerez taşımadığı için /mcp ve /api bu yolla kimlik doğrular.
public class McpAnahtarHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtar";

    // API controller'larında: giriş çerezi veya Bearer anahtar kabul edilir.
    // [Authorize] özniteliği sabit değer istediği için Identity'nin çerez şeması adı ("Identity.Application") açık yazılır.
    public const string CerezVeyaAnahtar = "Identity.Application," + SemaAdi;

    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    public McpAnahtarHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, UserManager<Kullanici> kullanicilar, SignInManager<Kullanici> girisYoneticisi)
        : base(options, logger, encoder)
    {
        _kullanicilar = kullanicilar;
        _girisYoneticisi = girisYoneticisi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        // Başlık yoksa bu şema karar vermez; çerezle gelen istek çerez şemasıyla doğrulanır.
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var anahtar = baslik["Bearer ".Length..].Trim();
        if (anahtar.Length == 0)
            return AuthenticateResult.Fail("Anahtar boş.");

        var kullanici = await _kullanicilar.Users.FirstOrDefaultAsync(k => k.McpAnahtari == anahtar);
        if (kullanici == null)
            return AuthenticateResult.Fail("Geçersiz anahtar.");

        // Kimlik Identity'nin kendi yöntemiyle oluşturulur: kullanıcı id'si ve rolleri eklenir.
        // Böylece [Authorize(Roles = "Admin")] ve User.FindFirstValue(ClaimTypes.NameIdentifier) Bearer istekte de çalışır.
        var kimlik = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, SemaAdi));
    }

    // Anahtarsız veya geçersiz anahtarlı istek: 401 ve istemciye hangi yöntemin beklendiği söylenir.
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
