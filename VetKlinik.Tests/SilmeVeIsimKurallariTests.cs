using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// Aşama 3 iyileştirmeleri: aynı isimli hayvan ve bağlı kaydı olan klinik/hizmet/hayvan silme
public class SilmeVeIsimKurallariTests
{
    [Fact]
    public async Task AyniSahip_AyniIsim_BuyukKucukHarfFarkiYok()
    {
        using var ortam = new TestOrtami();
        var servis = new EvcilHayvanService(ortam.Context);

        Assert.True(await servis.AyniIsimVarMiAsync(TestOrtami.UyeA, "Pamuk"));
        Assert.True(await servis.AyniIsimVarMiAsync(TestOrtami.UyeA, "  pamuk "));
    }

    [Fact]
    public async Task AyniIsim_BaskaSahipteVeyaKendisiyse_Serbest()
    {
        using var ortam = new TestOrtami();
        var servis = new EvcilHayvanService(ortam.Context);

        Assert.False(await servis.AyniIsimVarMiAsync(TestOrtami.UyeB, "Pamuk"));             // başka üyenin Pamuk'u olabilir
        Assert.False(await servis.AyniIsimVarMiAsync(TestOrtami.UyeA, "Pamuk", ortam.Pamuk)); // düzenlemede kendisi
        Assert.False(await servis.AyniIsimVarMiAsync(TestOrtami.UyeA, ""));
    }

    [Fact]
    public async Task TurkceHarfliIsim_BirebirAyniysa_Yakalanir()
    {
        using var ortam = new TestOrtami();
        var servis = new EvcilHayvanService(ortam.Context);

        Assert.True(await servis.AyniIsimVarMiAsync(TestOrtami.UyeB, "Karabaş"));
    }

    [Fact]
    public async Task HekimiOlanKlinik_Silinmez()
    {
        using var ortam = new TestOrtami();
        var servis = new KlinikService(ortam.Context);
        var bos = new Klinik { Ad = "Şube", Adres = "Sakarya", Telefon = "0264 111 11 11" };
        ortam.Context.Klinikler.Add(bos);
        ortam.Context.SaveChanges();

        // Hizmeti yok ama bir hekim bu kliniğe bağlı → silinmemeli (önceden FOREIGN KEY hatası, 500)
        var ali = ortam.Context.Veterinerler.Find(ortam.VetAli)!;
        ali.KlinikId = bos.Id;
        ortam.Context.SaveChanges();
        Assert.False(await servis.DeleteAsync(bos.Id));

        // Hekim geri taşınınca silinebilir
        ali.KlinikId = ortam.Context.Klinikler.First(k => k.Id != bos.Id).Id;
        ortam.Context.SaveChanges();
        Assert.True(await servis.DeleteAsync(bos.Id));
    }

    [Fact]
    public async Task RandevusuOlanHizmetVeHayvan_Silinmez()
    {
        using var ortam = new TestOrtami();
        ortam.RandevuEkle(ortam.Pamuk, ortam.VetAli, ortam.Muayene, TestOrtami.Sali.AddHours(10));

        Assert.False(await new HizmetService(ortam.Context).DeleteAsync(ortam.Muayene));
        var sonuc = await new EvcilHayvanService(ortam.Context).DeleteAsync(ortam.Pamuk);
        Assert.Equal(HataTuru.Cakisma, sonuc.Tur);
    }
}
