using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

public class VeterinerMusaitlikServiceTests
{
    // Admin > Veteriner > Müsaitlik Düzenle akışı: controller önce kaydı okur, sonra formdan gelen
    // yeni nesneyle (aynı Id) UpdateAsync çağırır. Okunan kayıt izlenirse EF hata fırlatıyordu (500).
    [Fact]
    public async Task OkuSonraGuncelle_AyniIdIleYeniNesne_HataVermez()
    {
        using var ortam = new TestOrtami();
        var servis = new VeterinerMusaitlikService(ortam.Context);
        var pazartesi = await ortam.Context.VeterinerMusaitliklar.AsNoTracking()
            .FirstAsync(m => m.VeterinererId == ortam.VetAli && m.Gun == DayOfWeek.Monday);
        ortam.Context.ChangeTracker.Clear();

        var okunan = await servis.GetByIdAsync(pazartesi.Id);
        Assert.NotNull(okunan);

        var formdanGelen = new VeterinerMusaitlik
        {
            Id = pazartesi.Id,
            VeterinererId = ortam.VetAli,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new(10, 0),
            BitisSaati = new(16, 0)
        };
        await servis.UpdateAsync(formdanGelen);

        ortam.Context.ChangeTracker.Clear();
        var kayit = await ortam.Context.VeterinerMusaitliklar.FindAsync(pazartesi.Id);
        Assert.Equal(new TimeOnly(10, 0), kayit!.BaslangicSaati);
        Assert.Equal(new TimeOnly(16, 0), kayit.BitisSaati);
    }

    [Fact]
    public async Task Guncelle_BaskaGuneTasima_OGunKayitVarsaReddedilir()
    {
        using var ortam = new TestOrtami();
        var servis = new VeterinerMusaitlikService(ortam.Context);
        var sali = await ortam.Context.VeterinerMusaitliklar.AsNoTracking()
            .FirstAsync(m => m.VeterinererId == ortam.VetAli && m.Gun == DayOfWeek.Tuesday);
        ortam.Context.ChangeTracker.Clear();

        // Salı kaydını Pazartesi'ye çekmek: Dr. Ali'nin Pazartesi kaydı zaten var
        var tasinan = new VeterinerMusaitlik { Id = sali.Id, VeterinererId = ortam.VetAli, Gun = DayOfWeek.Monday, BaslangicSaati = new(9, 0), BitisSaati = new(12, 0) };
        var hata = await Assert.ThrowsAsync<ArgumentException>(() => servis.UpdateAsync(tasinan));

        Assert.Equal("Bu gün için zaten müsaitlik tanımlı.", hata.Message);
        Assert.Equal(1, await ortam.Context.VeterinerMusaitliklar.CountAsync(m => m.VeterinererId == ortam.VetAli && m.Gun == DayOfWeek.Monday));
    }

    [Fact]
    public async Task Guncelle_BitisBaslangictanOnce_Reddedilir()
    {
        using var ortam = new TestOrtami();
        var servis = new VeterinerMusaitlikService(ortam.Context);
        var kayit = await ortam.Context.VeterinerMusaitliklar.AsNoTracking().FirstAsync(m => m.VeterinererId == ortam.VetAli);
        ortam.Context.ChangeTracker.Clear();

        var hatali = new VeterinerMusaitlik { Id = kayit.Id, VeterinererId = ortam.VetAli, Gun = kayit.Gun, BaslangicSaati = new(15, 0), BitisSaati = new(9, 0) };

        await Assert.ThrowsAsync<ArgumentException>(() => servis.UpdateAsync(hatali));
    }
}
