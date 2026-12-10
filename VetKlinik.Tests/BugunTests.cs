using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using VetKlinik.Mcp;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// Yerel saati UTC+3 (Türkiye) olan sabit saat. UTC ile yerel saat farklı olduğu için
// kod yanlışlıkla UTC kullanırsa bu testler yakalar.
public class TurkiyeSaati(DateTime utcSimdi) : TimeProvider
{
    private static readonly TimeZoneInfo Utc3 =
        TimeZoneInfo.CreateCustomTimeZone("UTC+3", TimeSpan.FromHours(3), "UTC+3", "UTC+3");

    public override TimeZoneInfo LocalTimeZone => Utc3;
    public override DateTimeOffset GetUtcNow() => new(utcSimdi, TimeSpan.Zero);
}

// "Bugün" ile ilgili kurallar: geçmiş saatler listelenmez, panelde bugünün randevuları
public class BugunTests : IDisposable
{
    private readonly TestOrtami _t = new();

    // UTC 12:00 = yerel 15:00, 7 Ocak 2030 Pazartesi
    private static readonly DateTime UtcSimdi = new(2030, 1, 7, 12, 0, 0);
    private static readonly DateOnly Bugun = new(2030, 1, 7);

    public void Dispose() => _t.Dispose();

    private UygunlukService YerelUygunluk() => new(_t.Context, new TurkiyeSaati(UtcSimdi));

    [Fact]
    public async Task Bugun_icin_yerel_saatten_onceki_bos_saatler_listelenmez()
    {
        var saatler = await YerelUygunluk().UygunSaatlerAsync(_t.VetAli, _t.Muayene, Bugun);

        Assert.Equal(new TimeOnly(15, 15), saatler.First()); // yerel saat 15:00
        Assert.All(saatler, s => Assert.True(s > new TimeOnly(15, 0)));
    }

    [Fact]
    public async Task Bugun_icin_gecmis_saatler_dolu_listesinde_de_yer_almaz()
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Kisirlastirma, new DateTime(2030, 1, 7, 10, 0, 0)); // geçmişte
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, new DateTime(2030, 1, 7, 16, 0, 0));       // ileride

        var liste = await YerelUygunluk().UygunHekimlerAsync(_t.Muayene, Bugun, _t.VetAli, doluDahil: true);
        var ali = Assert.Single(liste);

        Assert.All(ali.Saatler, s => Assert.True(s > new TimeOnly(15, 0)));
        Assert.All(ali.DoluSaatler!, d => Assert.True(d.Saat > new TimeOnly(15, 0)));
        Assert.Equal([new TimeOnly(16, 0)], ali.DoluSaatler!.Select(d => d.Saat));
    }

    [Fact]
    public async Task Mcp_uygun_saatler_gecmis_saatleri_gostermez()
    {
        var saat = new TurkiyeSaati(UtcSimdi);
        var uygunluk = new UygunlukService(_t.Context, saat);
        var randevular = new RandevuService(_t.Context, uygunluk, saat);
        var kimlik = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, TestOrtami.UyeA), new Claim(ClaimTypes.Role, "Uye")], "McpToken");
        var erisim = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(kimlik) } };
        var araclar = new VetKlinikAraclari(erisim, new HizmetService(_t.Context), new EvcilHayvanService(_t.Context), uygunluk, randevular, saat);

        var metin = await araclar.UygunSaatler(_t.Muayene, "2030-01-07");

        Assert.Contains("15:15", metin);
        Assert.DoesNotContain("09:00", metin);
        Assert.DoesNotContain("12:15", metin); // UTC'ye göre hesaplansaydı ilk saat bu olurdu
        Assert.DoesNotContain("15:00,", metin);
    }

    [Fact]
    public async Task Panelde_bugunun_bekleyen_onaylanan_ve_tamamlanan_randevulari_gosterilir()
    {
        var gun = TestOrtami.Simdi.Date;
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, gun.AddHours(10), RandevuDurumu.Bekliyor);
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, gun.AddHours(11), RandevuDurumu.Onaylandi);
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, gun.AddHours(9), RandevuDurumu.Tamamlandi);
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, gun.AddHours(13), RandevuDurumu.IptalEdildi);
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, gun.AddHours(14), RandevuDurumu.Reddedildi);
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, gun.AddDays(1).AddHours(10), RandevuDurumu.Bekliyor); // yarın

        var liste = await _t.Randevular.BugunkuRandevularAsync();

        Assert.Equal([RandevuDurumu.Tamamlandi, RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi], liste.Select(r => r.Durum));
    }

    [Fact]
    public async Task Panelde_bugun_yerel_tarihe_gore_belirlenir()
    {
        // UTC 6 Ocak 22:00 = yerel 7 Ocak 01:00; "bugün" 7 Ocak olmalı
        var saat = new TurkiyeSaati(new DateTime(2030, 1, 6, 22, 0, 0));
        var randevular = new RandevuService(_t.Context, new UygunlukService(_t.Context, saat), saat);
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, new DateTime(2030, 1, 7, 10, 0, 0), RandevuDurumu.Bekliyor);
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, new DateTime(2030, 1, 6, 10, 0, 0), RandevuDurumu.Bekliyor);

        var liste = await randevular.BugunkuRandevularAsync();

        Assert.Equal(new DateTime(2030, 1, 7, 10, 0, 0), Assert.Single(liste).BaslangicZamani);
    }
}
