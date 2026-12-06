using System.Globalization;
using VetKlinik.Data;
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
})
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Giris";
    options.AccessDeniedPath = "/Account/ErisimReddedildi";
});

// MVC + Swagger
// Nullable açıkken MVC, "Klinik Klinik = null!" gibi navigation alanlarını gizlice zorunlu sayar
// ve formlar sessizce reddedilir. Zorunluluk yalnızca açık [Required] attribute'larıyla belirlenir.
builder.Services.AddControllersWithViews(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Services
builder.Services.AddScoped<IKlinikService, KlinikService>();
builder.Services.AddScoped<IHizmetService, HizmetService>();
builder.Services.AddScoped<IUzmanlikAlaniService, UzmanlikAlaniService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IVeterinerMusaitlikService, VeterinerMusaitlikService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiKaydiService, AsiKaydiService>();
builder.Services.AddScoped<IFotografService, FotografService>();
builder.Services.AddScoped<IUygunlukService, UygunlukService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();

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
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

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
app.UseStatusCodePagesWithReExecute("/Durum/{0}");
app.UseHttpsRedirection();
app.UseRouting();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "admin",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
