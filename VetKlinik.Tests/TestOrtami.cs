using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// Testlerde "şimdi" sabittir; böylece sonuçlar çalıştırılan güne göre değişmez.
public class SabitSaat(DateTime simdi) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(simdi, TimeSpan.Zero);
}

// Her test için bellekte (SQLite in-memory) yeni bir veritabanı ve küçük bir örnek veri seti.
//   Şimdi: 7 Ocak 2030 Pazartesi 12:00
//   Klinik: Pazartesi-Cuma 09:00-18:00, Cumartesi kapalı (Kapali = true), Pazar kaydı yok
//   Dr. Ali Ak:  Pazartesi-Cuma 09:00-17:00, bütün hizmetler
//   Dr. Can Er:  yalnızca Salı 13:00-19:00 (klinik 18:00'de kapanır), yalnızca Muayene
//   Hizmetler: Muayene 15 dk / 150 ₺, Kısırlaştırma 60 dk / 1500 ₺, Diş Temizliği 45 dk / 800 ₺
//   Hayvanlar: Pamuk (Üye A), Karabaş (Üye B)
public sealed class TestOrtami : IDisposable
{
    public static readonly DateTime Simdi = new(2030, 1, 7, 12, 0, 0);   // Pazartesi
    public static readonly DateTime Sali = new(2030, 1, 8);               // ertesi gün
    public static readonly DateTime Cumartesi = new(2030, 1, 12);

    public const string UyeA = "uye-a";
    public const string UyeB = "uye-b";
    public const string VetAliUser = "vet-ali";
    public const string VetCanUser = "vet-can";

    private readonly SqliteConnection _baglanti;

    public AppDbContext Context { get; }
    public UygunlukService Uygunluk { get; }
    public RandevuService Randevular { get; }
    public McpAnahtarService McpAnahtarlari { get; }
    public SabitSaat Saat { get; }

    public int VetAli { get; private set; }
    public int VetCan { get; private set; }
    public int Muayene { get; private set; }
    public int Kisirlastirma { get; private set; }
    public int DisTemizligi { get; private set; }
    public int Pamuk { get; private set; }
    public int Karabas { get; private set; }

    public TestOrtami()
    {
        // In-memory SQLite bağlantı açık kaldığı sürece yaşar; gerçek SQL ve transaction davranışı test edilir
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_baglanti).Options;
        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();
        OrnekVeri();

        Saat = new SabitSaat(Simdi);
        Uygunluk = new UygunlukService(Context, Saat);
        Randevular = new RandevuService(Context, Uygunluk, Saat);
        McpAnahtarlari = new McpAnahtarService(Context, Saat);
    }

    private void OrnekVeri()
    {
        foreach (var id in new[] { UyeA, UyeB, VetAliUser, VetCanUser })
            Context.Users.Add(new AppUser { Id = id, UserName = id, Email = $"{id}@test.com" });

        var klinik = new Klinik { Ad = "Test Kliniği", Adres = "Sakarya", Telefon = "0264" };
        Context.Klinikler.Add(klinik);
        Context.SaveChanges();

        for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
            Context.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati { KlinikId = klinik.Id, Gun = gun, AciliseSaati = new(9, 0), KapanisSaati = new(18, 0) });
        Context.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati { KlinikId = klinik.Id, Gun = DayOfWeek.Saturday, AciliseSaati = new(9, 0), KapanisSaati = new(13, 0), Kapali = true });

        var muayene = new Hizmet { KlinikId = klinik.Id, Ad = "Muayene", SureDakika = 15, Ucret = 150 };
        var kisirlastirma = new Hizmet { KlinikId = klinik.Id, Ad = "Kısırlaştırma", SureDakika = 60, Ucret = 1500 };
        var dis = new Hizmet { KlinikId = klinik.Id, Ad = "Diş Temizliği", SureDakika = 45, Ucret = 800 };
        Context.Hizmetler.AddRange(muayene, kisirlastirma, dis);

        var ali = new Veteriner { UserId = VetAliUser, KlinikId = klinik.Id, Unvan = "Dr.", Ad = "Ali", Soyad = "Ak" };
        var can = new Veteriner { UserId = VetCanUser, KlinikId = klinik.Id, Unvan = "Dr.", Ad = "Can", Soyad = "Er" };
        Context.Veterinerler.AddRange(ali, can);
        Context.SaveChanges();

        for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
            Context.VeterinerMusaitliklar.Add(new VeterinerMusaitlik { VeterinererId = ali.Id, Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(17, 0) });
        Context.VeterinerMusaitliklar.Add(new VeterinerMusaitlik { VeterinererId = can.Id, Gun = DayOfWeek.Tuesday, BaslangicSaati = new(13, 0), BitisSaati = new(19, 0) });

        foreach (var h in new[] { muayene, kisirlastirma, dis })
            Context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinererId = ali.Id, HizmetId = h.Id });
        Context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinererId = can.Id, HizmetId = muayene.Id });

        var pamuk = new EvcilHayvan { SahipId = UyeA, Ad = "Pamuk", Tur = "Köpek", DogumTarihi = new(2022, 1, 1) };
        var karabas = new EvcilHayvan { SahipId = UyeB, Ad = "Karabaş", Tur = "Köpek", DogumTarihi = new(2021, 1, 1) };
        Context.EvcilHayvanlar.AddRange(pamuk, karabas);
        Context.SaveChanges();

        VetAli = ali.Id; VetCan = can.Id;
        Muayene = muayene.Id; Kisirlastirma = kisirlastirma.Id; DisTemizligi = dis.Id;
        Pamuk = pamuk.Id; Karabas = karabas.Id;
    }

    // Kuralları atlayarak doğrudan kayıt ekler (geçmiş tarihli ya da belirli durumdaki randevular için)
    public Randevu RandevuEkle(int hayvanId, int vetId, int hizmetId, DateTime baslangic, RandevuDurumu durum = RandevuDurumu.Onaylandi)
    {
        var hizmet = Context.Hizmetler.Find(hizmetId)!;
        var randevu = new Randevu
        {
            EvcilHayvanId = hayvanId, VeterinererId = vetId, HizmetId = hizmetId,
            BaslangicZamani = baslangic, BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
            Ucret = hizmet.Ucret, Durum = durum, OlusturulmaTarihi = Simdi
        };
        Context.Randevular.Add(randevu);
        Context.SaveChanges();
        return randevu;
    }

    // MCP araçlarını, McpToken ile doğrulanmış bir kullanıcının isteğiymiş gibi kurar
    public VetKlinikAraclari Araclar(string kullaniciId, string rol = "Uye")
    {
        var kimlik = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, kullaniciId), new Claim(ClaimTypes.Role, rol)], "McpToken");
        var erisim = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(kimlik) } };
        return new VetKlinikAraclari(erisim, new HizmetService(Context), new EvcilHayvanService(Context), Uygunluk, Randevular, Saat);
    }

    public void Dispose()
    {
        Context.Dispose();
        _baglanti.Dispose();
    }
}
