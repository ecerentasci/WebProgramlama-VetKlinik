using System.Text.Json;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// Randevu sihirbazında dolu saatlerin gösterilmesi ve tıklanınca çıkan çakışma mesajı
public class DoluSaatlerTests
{
    private static DateTime Sali(int saat, int dakika = 0) => TestOrtami.Sali.AddHours(saat).AddMinutes(dakika);

    [Fact]
    public async Task Kisirlastirma10da_Muayene_10_00Dan10_45eKadarDolu_11_00Bos()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetAli, ortam.Kisirlastirma, Sali(10)); // 10:00-11:00

        var dolu = await ortam.Uygunluk.DoluSaatlerAsync(ortam.VetAli, ortam.Muayene, DateOnly.FromDateTime(TestOrtami.Sali));
        var bos = await ortam.Uygunluk.UygunSaatlerAsync(ortam.VetAli, ortam.Muayene, DateOnly.FromDateTime(TestOrtami.Sali));

        Assert.Equal(new[] { new TimeOnly(10, 0), new(10, 15), new(10, 30), new(10, 45) }, dolu.Select(d => d.Saat));
        Assert.Contains(new TimeOnly(9, 45), bos);   // 09:45-10:00 uç uca, çakışmaz
        Assert.Contains(new TimeOnly(11, 0), bos);
        Assert.DoesNotContain(new TimeOnly(10, 30), bos);
    }

    [Fact]
    public async Task HizmetSuresiCakismayaDahil_UzunHizmetteOncekiSaatlerDeDolu()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetAli, ortam.Kisirlastirma, Sali(10));

        // 45 dakikalık Diş Temizliği 09:30'da başlarsa 10:15'te biter → 10:00 randevusuyla çakışır
        var dolu = await ortam.Uygunluk.DoluSaatlerAsync(ortam.VetAli, ortam.DisTemizligi, DateOnly.FromDateTime(TestOrtami.Sali));

        Assert.Contains(dolu, d => d.Saat == new TimeOnly(9, 30));
        Assert.Contains(dolu, d => d.Saat == new TimeOnly(10, 45));
        Assert.DoesNotContain(dolu, d => d.Saat == new TimeOnly(9, 15)); // 09:15-10:00 uç uca
    }

    [Fact]
    public async Task DoluSaatMesaji_KontrolEtAsyncMesajiylaAyni_VeBaskaHayvanAdiSizmaz()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetAli, ortam.Kisirlastirma, Sali(10)); // Üye A'nın hayvanı

        // Üye B kendi hayvanı Karabaş ile bakıyor
        var dolu = await ortam.Uygunluk.DoluSaatlerAsync(ortam.VetAli, ortam.Muayene, DateOnly.FromDateTime(TestOrtami.Sali), ortam.Karabas);
        var mesaj = dolu.Single(d => d.Saat == new TimeOnly(10, 30)).Mesaj;
        var kontrol = await ortam.Uygunluk.KontrolEtAsync(ortam.VetAli, ortam.Muayene, ortam.Karabas, Sali(10, 30));

        Assert.Equal(kontrol.Hata, mesaj);
        Assert.Equal("Dr. Ali Ak 10:00-11:00 arasında başka bir randevuda. En yakın boş saat 11:00.", mesaj);
        Assert.DoesNotContain("Pamuk", mesaj);
    }

    [Fact]
    public async Task AyniHayvaninBaskaHekimdekiRandevusu_DoluVeHayvanMesaji()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetCan, ortam.Muayene, Sali(14)); // Pamuk 14:00'te Dr. Can'da

        var dolu = await ortam.Uygunluk.DoluSaatlerAsync(ortam.VetAli, ortam.Muayene, DateOnly.FromDateTime(TestOrtami.Sali), ortam.Pamuk);

        var saat = Assert.Single(dolu);
        Assert.Equal(new TimeOnly(14, 0), saat.Saat);
        Assert.Equal("Pamuk adlı hayvanın 14:00-14:15 arasında başka bir randevusu var.", saat.Mesaj);
    }

    [Fact]
    public async Task SuresiMusaitlikSonunuAsanSaat_HicGosterilmez()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetAli, ortam.Kisirlastirma, Sali(16)); // 16:00-17:00
        var tarih = DateOnly.FromDateTime(TestOrtami.Sali);

        var dolu = await ortam.Uygunluk.DoluSaatlerAsync(ortam.VetAli, ortam.Kisirlastirma, tarih);
        var bos = await ortam.Uygunluk.UygunSaatlerAsync(ortam.VetAli, ortam.Kisirlastirma, tarih);

        // Dr. Ali 17:00'de bitiriyor: 60 dk'lık hizmet için son başlangıç 16:00. 16:15 ne boş ne dolu listesinde.
        Assert.Contains(dolu, d => d.Saat == new TimeOnly(16, 0));
        Assert.DoesNotContain(dolu, d => d.Saat > new TimeOnly(16, 0));
        Assert.DoesNotContain(bos, s => s > new TimeOnly(16, 0));
    }

    [Fact]
    public async Task UygunHekimler_DoluDahilIstenmezse_EskiCevapAyni()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetAli, ortam.Kisirlastirma, Sali(10));
        var tarih = DateOnly.FromDateTime(TestOrtami.Sali);

        var eski = await ortam.Uygunluk.UygunHekimlerAsync(ortam.Muayene, tarih, ortam.VetAli);
        var yeni = await ortam.Uygunluk.UygunHekimlerAsync(ortam.Muayene, tarih, ortam.VetAli, doluDahil: true);

        Assert.Null(Assert.Single(eski).DoluSaatler);
        Assert.Equal(eski[0].Saatler, yeni[0].Saatler);
        Assert.Equal(4, yeni[0].DoluSaatler!.Count);

        // API JSON'u: doluSaatler istenmezse alan hiç yazılmaz (geriye uyumlu)
        var eskiJson = JsonSerializer.Serialize(eski[0].ToDto(), JsonSerializerOptions.Web);
        var yeniJson = JsonSerializer.Serialize(yeni[0].ToDto(), JsonSerializerOptions.Web);
        Assert.DoesNotContain("doluSaatler", eskiJson);
        Assert.Contains("\"doluSaatler\":[{\"saat\":\"10:00\",\"mesaj\":", yeniJson);
    }

    [Fact]
    public async Task ButunSaatleriDoluHekim_DoluDahilseListedeKalir()
    {
        using var ortam = new TestOrtami();
        // Dr. Can Salı 13:00-19:00 çalışıyor, klinik 18:00'de kapanıyor → 13:00-18:00 arası tamamen dolu
        for (var saat = 13; saat < 18; saat++)
            ortam.RandevuEkle(ortam.Karabas, ortam.VetCan, ortam.Muayene, Sali(saat), Models.Entities.RandevuDurumu.Onaylandi);
        for (var saat = 13; saat < 18; saat++)
            foreach (var dk in new[] { 15, 30, 45 })
                ortam.RandevuEkle(ortam.Karabas, ortam.VetCan, ortam.Muayene, Sali(saat, dk));
        var tarih = DateOnly.FromDateTime(TestOrtami.Sali);

        Assert.Empty(await ortam.Uygunluk.UygunHekimlerAsync(ortam.Muayene, tarih, ortam.VetCan));
        var hekim = Assert.Single(await ortam.Uygunluk.UygunHekimlerAsync(ortam.Muayene, tarih, ortam.VetCan, doluDahil: true));
        Assert.Empty(hekim.Saatler);
        Assert.Equal(20, hekim.DoluSaatler!.Count);
        Assert.All(hekim.DoluSaatler, d => Assert.EndsWith("Bu gün için başka boş saat kalmadı.", d.Mesaj));
    }
}
