using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

public class KlinikCalismaSaatiServiceTests
{
    private static int KlinikId(TestOrtami ortam) => ortam.Context.Klinikler.Select(k => k.Id).First();

    [Fact]
    public async Task Ekle_KapanisAcilistanOnce_HataDoner()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikCalismaSaatiService(ortam.Context);
        var saat = new KlinikCalismaSaati { KlinikId = KlinikId(ortam), Gun = DayOfWeek.Sunday, AciliseSaati = new(12, 0), KapanisSaati = new(10, 0) };

        var hatalar = await servis.KuralHatalariAsync(saat);

        Assert.Contains("Kapanış saati açılış saatinden sonra olmalıdır.", hatalar);
        await Assert.ThrowsAsync<ArgumentException>(() => servis.CreateAsync(saat));
    }

    [Fact]
    public async Task Ekle_AyniGunIkinciKez_HataDoner()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikCalismaSaatiService(ortam.Context);
        var saat = new KlinikCalismaSaati { KlinikId = KlinikId(ortam), Gun = DayOfWeek.Monday, AciliseSaati = new(9, 0), KapanisSaati = new(12, 0) };

        Assert.Contains("Bu gün için zaten çalışma saati tanımlı.", await servis.KuralHatalariAsync(saat));
    }

    [Fact]
    public async Task Ekle_GecerliPazar_Kaydedilir()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikCalismaSaatiService(ortam.Context);
        var saat = new KlinikCalismaSaati { KlinikId = KlinikId(ortam), Gun = DayOfWeek.Sunday, AciliseSaati = new(10, 0), KapanisSaati = new(14, 0) };

        Assert.Empty(await servis.KuralHatalariAsync(saat));
        await servis.CreateAsync(saat);

        Assert.Equal(7, (await servis.GetByKlinikIdAsync(saat.KlinikId)).Count);
    }

    [Fact]
    public async Task Guncelle_OkuSonraYeniNesne_DegerlerDegisir()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikCalismaSaatiService(ortam.Context);
        var klinikId = KlinikId(ortam);
        var pazartesi = await ortam.Context.KlinikCalismaSaatleri.AsNoTracking().FirstAsync(k => k.Gun == DayOfWeek.Monday);
        ortam.Context.ChangeTracker.Clear();

        Assert.NotNull(await servis.GetByIdAsync(pazartesi.Id, klinikId));
        var sonuc = await servis.UpdateAsync(new KlinikCalismaSaati { Id = pazartesi.Id, KlinikId = klinikId, Gun = DayOfWeek.Monday, AciliseSaati = new(8, 30), KapanisSaati = new(17, 30) });

        Assert.True(sonuc);
        ortam.Context.ChangeTracker.Clear();
        Assert.Equal(new TimeOnly(8, 30), (await ortam.Context.KlinikCalismaSaatleri.FindAsync(pazartesi.Id))!.AciliseSaati);
    }

    [Fact]
    public async Task Guncelle_BaskaBirGuneTasima_AyniGunVarsaReddedilir()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikCalismaSaatiService(ortam.Context);
        var klinikId = KlinikId(ortam);
        var sali = await ortam.Context.KlinikCalismaSaatleri.AsNoTracking().FirstAsync(k => k.Gun == DayOfWeek.Tuesday);
        ortam.Context.ChangeTracker.Clear();

        // Salı kaydını Pazartesi'ye taşımak: Pazartesi zaten var
        var tasinan = new KlinikCalismaSaati { Id = sali.Id, KlinikId = klinikId, Gun = DayOfWeek.Monday, AciliseSaati = new(9, 0), KapanisSaati = new(18, 0) };
        Assert.Contains("Bu gün için zaten çalışma saati tanımlı.", await servis.KuralHatalariAsync(tasinan));
        await Assert.ThrowsAsync<ArgumentException>(() => servis.UpdateAsync(tasinan));

        // Aynı günde kalıp saat değiştirmek ise serbest (kendisiyle çakışmaz)
        var ayniGun = new KlinikCalismaSaati { Id = sali.Id, KlinikId = klinikId, Gun = DayOfWeek.Tuesday, AciliseSaati = new(10, 0), KapanisSaati = new(18, 0) };
        Assert.Empty(await servis.KuralHatalariAsync(ayniGun));
    }

    [Fact]
    public async Task BaskaKlinikIdIle_KayitBulunmaz()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikCalismaSaatiService(ortam.Context);
        var kayitId = ortam.Context.KlinikCalismaSaatleri.Select(k => k.Id).First();

        Assert.Null(await servis.GetByIdAsync(kayitId, 9999));
        Assert.False(await servis.DeleteAsync(kayitId, 9999));
    }
}
