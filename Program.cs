using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite. Bağlantı dizesi appsettings.json'daki "DefaultConnection".
// veteriner.db dosyası proje klasöründe oluşur ve .gitignore sayesinde repoya girmez.
var baglantiDizesi = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(baglantiDizesi));

// Identity: kullanıcılar Kullanici, roller IdentityRole; tablolar ApplicationDbContext'te.
// AddDefaultIdentity yerine AddIdentity: rolleri de içerir, hazır Razor sayfalarını getirmez.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    // Seed Admin parolası "sau" (3 karakter) olduğu için kurallar gevşetildi.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;

    // E-posta onayı yok; aynı e-postayla ikinci hesap açılamaz.
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

// Giriş çerezi her istekte veritabanındaki hesapla karşılaştırılır (varsayılan: 30 dakikada bir).
// Admin bir veterineri silerse ya da e-postasını/parolasını değiştirirse açık oturumu hemen kapanır.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// Giriş çerezi ayarları.
// Varsayılan davranış: girişsiz istek giriş sayfasına 302 ile yönlendirilir.
// /api ve /mcp istekleri tarayıcıdan gelmediği için yönlendirme yerine 401/403 döner.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Events.OnRedirectToLogin = context =>
    {
        if (ApiVeyaMcpIstegi(context.Request))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (ApiVeyaMcpIstegi(context.Request))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// API ve MCP için ikinci kimlik doğrulama yolu: "Authorization: Bearer <kişisel anahtar>".
// Varsayılan şema Identity'nin giriş çerezi olarak kalır; bu şema yalnızca adıyla istendiğinde çalışır.
builder.Services.AddAuthentication()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, VeterinerKlinik.Mcp.McpAnahtarHandler>(
        VeterinerKlinik.Mcp.McpAnahtarHandler.SemaAdi, null);

// /mcp ucu yalnızca anahtarla açılır (çerezle değil): anahtarsız veya geçersiz anahtarlı istek 401 alır.
builder.Services.AddAuthorization(options =>
    options.AddPolicy("Mcp", politika => politika
        .AddAuthenticationSchemes(VeterinerKlinik.Mcp.McpAnahtarHandler.SemaAdi)
        .RequireAuthenticatedUser()));

// MCP sunucusu (Streamable HTTP). Durumsuz: her istek kendi kimliğiyle gelir, sunucu oturum saklamaz.
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = ModelContextProtocol.AspNetCore.HttpServerSessionMode.Stateless)
    .WithTools<VeterinerKlinik.Mcp.KlinikAraclari>()
    .WithTools<VeterinerKlinik.Mcp.HayvanAraclari>();

builder.Services.AddControllersWithViews(options =>
{
    // ASP.NET'in hazır doğrulama mesajları İngilizce; formlarda Türkçe görünsün diye değiştirilir.
    // Örnek: süre alanına "abc" yazılırsa "The field ... must be a number." yerine bu mesaj çıkar.
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanına bir sayı girin.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    // Bu mesaja alan adı değil girilen değer gelir; o yüzden alan adı kullanılmaz.
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    mesajlar.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    // Action parametreleri için ayrı hazır mesajlar var (ör. API'de ?tarih=abc).
    mesajlar.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    mesajlar.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
    mesajlar.SetNonPropertyValueMustBeANumberAccessor(() => "Bir sayı girin.");
    // API'ye gövdesiz POST gelirse.
    mesajlar.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş; JSON gövde gönderin.");

    // Ondalık sayılar (ücret, kilo) Türkçe biçime göre okunur: "450,50" geçerli, "450.50" geçersiz.
    // Listenin başına eklenir ki MVC'nin varsayılan sayı okuyucusundan önce çalışsın.
    options.ModelBinderProviders.Insert(0, new VeterinerKlinik.ModelBinders.TurkceDecimalBinderProvider());

    // Doğrulama özniteliklerinde mesaj yazılmamışsa (ör. [StringLength(50)]) İngilizce yerine Türkçe mesaj kullanılır.
    // Hem sunucudaki hata mesajı hem tarayıcıdaki jQuery doğrulama mesajı (data-val-*) Türkçe olur.
    options.ModelMetadataDetailsProviders.Add(new VeterinerKlinik.ModelBinders.TurkceDogrulamaMesajlari());
})
.ConfigureApiBehaviorOptions(options =>
{
    // API'de hatalı parametre (ör. tarih=abc) gelince [ApiController] otomatik 400 döner.
    // Gövde, diğer API hatalarıyla aynı biçimde olsun: { "hata": "tarih: 'abc' değeri geçerli değil." }
    options.InvalidModelStateResponseFactory = context =>
    {
        // JSON gövde okunamadıysa hata anahtarı "$" ile başlar ("$" bozuk JSON, "$.hizmetId" yanlış türde alan).
        // JSON okuyucusunun mesajı İngilizce ve teknik olduğu için Türkçe bir mesaj verilir.
        var jsonHatasi = context.ModelState.Keys.FirstOrDefault(anahtar => anahtar.StartsWith('$')
            && context.ModelState[anahtar]!.Errors.Count > 0);
        if (jsonHatasi != null)
        {
            string jsonMetni = jsonHatasi.Length > 2
                ? $"{jsonHatasi[2..]}: değer geçerli değil (sayı veya \"2026-12-15T10:00:00\" biçiminde tarih bekleniyor)."
                : "İstek gövdesi geçerli bir JSON değil.";
            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new VeterinerKlinik.Dtos.ApiHataDto(jsonMetni));
        }

        var ilk = context.ModelState
            .Where(kayit => kayit.Value!.Errors.Count > 0)
            .Select(kayit => new { Parametre = kayit.Key, Mesaj = kayit.Value!.Errors[0].ErrorMessage })
            .FirstOrDefault();
        string metin = ilk == null ? "İstek geçersiz."
            : string.IsNullOrEmpty(ilk.Parametre) ? ilk.Mesaj
            : $"{ilk.Parametre}: {ilk.Mesaj}";
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new VeterinerKlinik.Dtos.ApiHataDto(metin));
    };
});

// Servis katmanı: iş kuralları burada. MVC, API ve MCP aynı servisleri kullanır.
// Scoped: her HTTP isteği için bir örnek oluşur (DbContext de böyle çalışır).
builder.Services.AddScoped<VeterinerKlinik.Services.IKlinikService, VeterinerKlinik.Services.KlinikService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IHizmetService, VeterinerKlinik.Services.HizmetService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IEvcilHayvanService, VeterinerKlinik.Services.EvcilHayvanService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IAsiService, VeterinerKlinik.Services.AsiService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IUzmanlikService, VeterinerKlinik.Services.UzmanlikService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IVeterinerService, VeterinerKlinik.Services.VeterinerService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IRandevuService, VeterinerKlinik.Services.RandevuService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IOzetService, VeterinerKlinik.Services.OzetService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IKullaniciService, VeterinerKlinik.Services.KullaniciService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IMuayeneNotuService, VeterinerKlinik.Services.MuayeneNotuService>();
builder.Services.AddScoped<VeterinerKlinik.Services.IRaporService, VeterinerKlinik.Services.RaporService>();

var app = builder.Build();

// Açılışta veritabanı kurulumu: bekleyen migration'lar uygulanır, ardından roller,
// Admin hesapları ve demo veri eklenir. Repo klonlanıp çalıştırılınca veritabanı kendiliğinden oluşur.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
    await SeedData.BaslatAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Güvenlik başlıkları: tarayıcı dosya türünü tahmin etmez (nosniff), site başka bir sitenin
// çerçevesi (iframe) içinde açılamaz (tıklama tuzağına karşı), başka sitelere tam adres gönderilmez.
app.Use(async (context, sonraki) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    await sonraki();
});

// Uygulama her bilgisayarda tr-TR kültürüyle çalışır: "4,5" sayı olarak okunur, tarih ve para
// Türkçe biçimde yazılır. Desteklenen tek kültür tr-TR olduğu için tarayıcı dili bunu değiştirmez.
// Routing'den önce gelmeli; kültür, istek controller'a ulaşmadan ayarlanır.
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new List<CultureInfo> { turkce },
    SupportedUICultures = new List<CultureInfo> { turkce }
});

app.UseRouting();

// Önce kimlik doğrulama (kim?), sonra yetkilendirme (izni var mı?).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli gibi alanlar (Areas) için: /Admin/Klinik/Edit/3
// Bu kural varsayılan kuraldan önce gelmeli, yoksa "Admin" bir controller adı sanılır.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: MCP Inspector'da taşıma türü "Streamable HTTP", adres http://localhost:5000/mcp,
// başlık "Authorization: Bearer <profil sayfasındaki anahtar>".
app.MapMcp("/mcp").RequireAuthorization("Mcp");

app.Run();

// İstek yolu /api veya /mcp ile başlıyorsa true.
static bool ApiVeyaMcpIstegi(HttpRequest istek) =>
    istek.Path.StartsWithSegments("/api") || istek.Path.StartsWithSegments("/mcp");
