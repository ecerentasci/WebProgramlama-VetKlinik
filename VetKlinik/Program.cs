using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Mcp;
using VetKlinik.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Kültür sabitlenir: tarih/ay adları Türkçe, ondalık ayırıcı nokta.
// Tarayıcıdaki <input type="number"> her zaman "3.5" gönderir; tr-TR varsayılanı bunu 35 okurdu.
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = ",";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

// EF Core ve SQLite
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=vetklinik.db";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// Identity
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;
    options.User.RequireUniqueEmail = true; // aynı e-postayla ikinci hesap açılamaz

    // Kaba kuvvet denemelerine karşı: 5 hatalı şifreden sonra hesap 5 dakika kilitlenir
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Giris";
    options.AccessDeniedPath = "/Account/ErisimReddedildi";

    // /api isteklerinde giriş sayfasına yönlendirme (302) yerine 401 / 403 + ProblemDetails dönülür.
    // Böylece jQuery ya da başka bir istemci HTML yerine anlamlı bir durum kodu alır.
    options.Events.OnRedirectToLogin = context =>
        ApiIsteginiYanitla(context, StatusCodes.Status401Unauthorized, "Bu işlem için giriş yapmanız gerekiyor.");
    options.Events.OnRedirectToAccessDenied = context =>
        ApiIsteginiYanitla(context, StatusCodes.Status403Forbidden, "Bu işlem için yetkiniz yok.");
});

// Çerezdeki güvenlik damgası dakikada bir veritabanıyla karşılaştırılır.
// Kullanıcı silinmişse (ör. veritabanı yeniden oluşturulduysa) çerez geçersiz sayılır ve oturum kapanır.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// MCP kimlik doğrulaması: "McpToken" şeması (Authorization: Bearer vk_...).
// Varsayılan şema Identity çerezi olarak kalır; bu şema yalnızca "Mcp" policy'sinde kullanılır.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthenticationHandler>(McpTokenAuthenticationHandler.SemaAdi, null);
builder.Services.AddAuthorization(options =>
    options.AddPolicy("Mcp", policy => policy
        .AddAuthenticationSchemes(McpTokenAuthenticationHandler.SemaAdi) // çerez /mcp için geçerli değil
        .RequireAuthenticatedUser()));

// MCP sunucusu (Streamable HTTP). Stateless: her istek bağımsızdır, kimlik her istekte anahtardan doğrulanır.
builder.Services.AddMcpServer(options =>
        options.ServerInfo = new() { Name = "VetKlinik", Version = "1.0.0" })
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VetKlinikAraclari>();

// MVC + Swagger
// Nullable açıkken MVC, "Klinik Klinik = null!" gibi navigation alanlarını gizlice zorunlu sayar
// ve formlar sessizce reddedilir. Zorunluluk yalnızca açık [Required] attribute'larıyla belirlenir.
builder.Services.AddControllersWithViews(options =>
    {
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        // "4,5" gibi virgüllü değer 45 okunmasın (bkz. Infrastructure/OndalikModelBinderProvider)
        options.ModelBinderProviders.Insert(0, new OndalikModelBinderProvider());

        // Model bağlama hata mesajları Türkçe (varsayılanları İngilizce: "The field X must be a number." vb.)
        var m = options.ModelBindingMessageProvider;
        m.SetValueMustBeANumberAccessor(alan => $"{alan} alanı sayı olmalıdır (ondalık ayırıcı olarak nokta kullanın).");
        m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"\"{deger}\" değeri {alan} alanı için geçerli değil.");
        m.SetValueIsInvalidAccessor(deger => $"\"{deger}\" değeri geçerli değil.");
        m.SetValueMustNotBeNullAccessor(alan => $"{alan} alanı boş bırakılamaz.");
        m.SetMissingBindRequiredValueAccessor(alan => $"{alan} değeri gönderilmedi.");
        m.SetMissingKeyOrValueAccessor(() => "Değer gönderilmedi.");
        m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"\"{deger}\" değeri geçerli değil.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan sayı olmalıdır.");
        m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} alanına girilen değer geçerli değil.");
    })
    // API'de enum'lar sayı değil ad olarak yazılır/okunur: "Durum": "Bekliyor"
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Razor çıktısında Türkçe harfler (ı, ş, ğ...) &#x131; gibi kodlanmadan yazılsın; sayfa kaynağı okunur kalır.
// HTML'e özel karakterler (<, >, &, ") yine kodlanır, XSS koruması değişmez.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

// Hata cevapları RFC 7807 ProblemDetails biçiminde
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "VetKlinik API", Version = "v1", Description = "Veteriner Kliniği Randevu ve Hasta Takip Sistemi REST API" });
    // Yalnızca /api uçları belgelenir (MVC sayfaları hariç)
    options.DocInclusionPredicate((_, api) => api.RelativePath?.StartsWith("api/") == true);
    // Controller'lardaki /// <summary> açıklamaları Swagger'da görünür
    var xmlDosyasi = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xmlDosyasi)) options.IncludeXmlComments(xmlDosyasi);
});

// Services
builder.Services.AddScoped<IKlinikService, KlinikService>();
builder.Services.AddScoped<IHizmetService, HizmetService>();
builder.Services.AddScoped<IUzmanlikAlaniService, UzmanlikAlaniService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IVeterinerMusaitlikService, VeterinerMusaitlikService>();
builder.Services.AddScoped<IKlinikCalismaSaatiService, KlinikCalismaSaatiService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiKaydiService, AsiKaydiService>();
builder.Services.AddScoped<IFotografService, FotografService>();
builder.Services.AddScoped<IUygunlukService, UygunlukService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IRaporService, RaporService>();
builder.Services.AddScoped<IMcpAnahtarService, McpAnahtarService>();

// "Şimdi"yi veren saat. Servisler DateTime.Now yerine bunu kullanır; testlerde sabit bir zaman verilir.
builder.Services.AddSingleton(TimeProvider.System);

// HttpContextAccessor
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Veritabanı migration ve seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    // Production'da hata ayrıntısı (stack trace) kullanıcıya gösterilmez:
    // site → Türkçe hata sayfası, /api ve /mcp → yalnızca 500 ProblemDetails
    app.UseWhen(context => ApiIstegiMi(context.Request), api => api.UseExceptionHandler());
    app.UseWhen(context => !ApiIstegiMi(context.Request), site => site.UseExceptionHandler("/Home/Error"));
    app.UseHsts();
}

// Temel güvenlik başlıkları: içerik tipi tahmini yok, sayfa başka sitede çerçeve içine alınamaz
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = [kultur],
    SupportedUICultures = [kultur]
});
// Türkçe hata sayfaları yalnızca site için; /api ve /mcp cevapları HTML sayfaya çevrilmez
app.UseWhen(context => !ApiIstegiMi(context.Request),
    site => site.UseStatusCodePagesWithReExecute("/Durum/{0}"));
app.UseHttpsRedirection();
app.UseRouting();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP ucu: yalnızca geçerli MCP erişim anahtarıyla (yoksa 401)
app.MapMcp("/mcp").RequireAuthorization("Mcp");

app.MapControllerRoute(
    name: "admin",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static bool ApiIstegiMi(HttpRequest request) =>
    request.Path.StartsWithSegments("/api") || request.Path.StartsWithSegments("/mcp");

static async Task ApiIsteginiYanitla(RedirectContext<CookieAuthenticationOptions> context, int durumKodu, string baslik)
{
    if (!ApiIstegiMi(context.Request))
    {
        context.Response.Redirect(context.RedirectUri); // site sayfaları: eskisi gibi giriş sayfasına
        return;
    }

    context.Response.StatusCode = durumKodu;
    var problemDetails = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
    await problemDetails.WriteAsync(new ProblemDetailsContext
    {
        HttpContext = context.HttpContext,
        ProblemDetails = { Status = durumKodu, Title = baslik }
    });
}
