using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// Randevu oluşturma, sahiplik, durum geçişleri ve rol yetkileri
public class RandevuServiceTests : IDisposable
{
    private readonly TestOrtami _t = new();
    public void Dispose() => _t.Dispose();

    private RandevuTalebi Talep(int hayvanId, int hizmetId, int saat) =>
        new(hayvanId, hizmetId, _t.VetAli, TestOrtami.Sali.AddHours(saat), null);

    [Fact]
    public async Task Yeni_randevu_bekliyor_durumunda_bitisi_sureye_gore_ve_ucret_kopyalanir()
    {
        var sonuc = await _t.Randevular.CreateForUserAsync(Talep(_t.Pamuk, _t.Kisirlastirma, 10), TestOrtami.UyeA);

        Assert.True(sonuc.Basarili);
        var r = sonuc.Veri!;
        Assert.Equal(RandevuDurumu.Bekliyor, r.Durum);
        Assert.Equal(TestOrtami.Sali.AddHours(11), r.BitisZamani); // 60 dk
        Assert.Equal(1500, r.Ucret);

        // Hizmetin ücreti sonradan değişse de randevudaki ücret değişmez
        var hizmet = await _t.Context.Hizmetler.FindAsync(_t.Kisirlastirma);
        hizmet!.Ucret = 2000;
        await _t.Context.SaveChangesAsync();
        Assert.Equal(1500, (await _t.Context.Randevular.AsNoTracking().FirstAsync(x => x.Id == r.Id)).Ucret);
    }

    [Fact]
    public async Task Baskasinin_hayvanina_randevu_alinamaz()
    {
        var sonuc = await _t.Randevular.CreateForUserAsync(Talep(_t.Pamuk, _t.Muayene, 10), TestOrtami.UyeB);

        Assert.Equal(HataTuru.Bulunamadi, sonuc.Tur);
        Assert.Equal(0, await _t.Context.Randevular.CountAsync());
    }

    [Fact]
    public async Task Ayni_saate_ikinci_randevu_reddedilir()
    {
        await _t.Randevular.CreateForUserAsync(Talep(_t.Pamuk, _t.Muayene, 10), TestOrtami.UyeA);

        var ikinci = await _t.Randevular.CreateForUserAsync(Talep(_t.Karabas, _t.Muayene, 10), TestOrtami.UyeB);

        Assert.Equal(HataTuru.Cakisma, ikinci.Tur);
        Assert.Equal(1, await _t.Context.Randevular.CountAsync());
    }

    [Theory]
    [InlineData(RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, true)]
    [InlineData(RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi, true)]
    [InlineData(RandevuDurumu.Bekliyor, RandevuDurumu.IptalEdildi, true)]
    [InlineData(RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi, true)]
    [InlineData(RandevuDurumu.Onaylandi, RandevuDurumu.IptalEdildi, true)]
    [InlineData(RandevuDurumu.Bekliyor, RandevuDurumu.Tamamlandi, false)]
    [InlineData(RandevuDurumu.Onaylandi, RandevuDurumu.Reddedildi, false)]
    [InlineData(RandevuDurumu.Tamamlandi, RandevuDurumu.Onaylandi, false)]
    [InlineData(RandevuDurumu.Reddedildi, RandevuDurumu.Onaylandi, false)]
    [InlineData(RandevuDurumu.IptalEdildi, RandevuDurumu.Bekliyor, false)]
    public void Durum_gecisleri(RandevuDurumu mevcut, RandevuDurumu yeni, bool gecerli)
    {
        Assert.Equal(gecerli, RandevuDurumMakinesi.GecisGecerliMi(mevcut, yeni));
    }

    [Fact]
    public async Task Baska_hekim_randevuyu_onaylayamaz_kendi_hekimi_onaylar()
    {
        var r = _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(10), RandevuDurumu.Bekliyor);

        var baskaHekim = await _t.Randevular.OnaylaAsync(r.Id, TestOrtami.VetCanUser, adminMi: false);
        Assert.Equal(HataTuru.Bulunamadi, baskaHekim.Tur);

        var kendiHekimi = await _t.Randevular.OnaylaAsync(r.Id, TestOrtami.VetAliUser, adminMi: false);
        Assert.True(kendiHekimi.Basarili);
        Assert.Equal(RandevuDurumu.Onaylandi, r.Durum);
    }

    [Fact]
    public async Task Uye_randevu_onaylayamaz()
    {
        var r = _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(10), RandevuDurumu.Bekliyor);

        var sonuc = await _t.Randevular.OnaylaAsync(r.Id, TestOrtami.UyeA, adminMi: false);

        Assert.Equal(HataTuru.Bulunamadi, sonuc.Tur);
        Assert.Equal(RandevuDurumu.Bekliyor, r.Durum);
    }

    [Fact]
    public async Task Gecersiz_gecis_serviste_reddedilir()
    {
        // Geçmiş saatli ama hâlâ Bekliyor: onaylanmadan tamamlanamaz
        var r = _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Simdi.AddHours(-2), RandevuDurumu.Bekliyor);

        var sonuc = await _t.Randevular.TamamlaAsync(r.Id, TestOrtami.VetAliUser, adminMi: false);

        Assert.Equal(HataTuru.Gecersiz, sonuc.Tur);
        Assert.Equal(RandevuDurumu.Bekliyor, r.Durum);
    }

    [Fact]
    public async Task Red_nedeni_zorunludur()
    {
        var r = _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(10), RandevuDurumu.Bekliyor);

        var bos = await _t.Randevular.ReddetAsync(r.Id, TestOrtami.VetAliUser, false, "  ");
        Assert.Equal(HataTuru.Gecersiz, bos.Tur);

        var dolu = await _t.Randevular.ReddetAsync(r.Id, TestOrtami.VetAliUser, false, "Hekim izinli");
        Assert.True(dolu.Basarili);
        Assert.Equal("Hekim izinli", r.RedNedeni);
    }

    [Fact]
    public async Task Uye_yalnizca_kendi_randevusunu_iptal_edebilir()
    {
        var r = _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(10));

        var baskasi = await _t.Randevular.IptalEtAsync(r.Id, TestOrtami.UyeB, adminMi: false);
        Assert.Equal(HataTuru.Bulunamadi, baskasi.Tur);

        var sahibi = await _t.Randevular.IptalEtAsync(r.Id, TestOrtami.UyeA, adminMi: false);
        Assert.True(sahibi.Basarili);
        Assert.Equal(RandevuDurumu.IptalEdildi, r.Durum);
    }

    [Fact]
    public async Task Muayene_notu_yalnizca_tamamlanmis_randevuya_yazilir()
    {
        var r = _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Simdi.AddHours(-2));
        var not = new MuayeneNotu { Teshis = "Sağlıklı", KiloOlcumu = 9.2m };

        var onaylidayken = await _t.Randevular.MuayeneNotuKaydetAsync(r.Id, not, TestOrtami.VetAliUser, false);
        Assert.Equal(HataTuru.Gecersiz, onaylidayken.Tur);

        Assert.True((await _t.Randevular.TamamlaAsync(r.Id, TestOrtami.VetAliUser, false)).Basarili);
        var tamamlaninca = await _t.Randevular.MuayeneNotuKaydetAsync(r.Id, not, TestOrtami.VetAliUser, false);

        Assert.True(tamamlaninca.Basarili);
        Assert.Equal(9.2m, (await _t.Context.EvcilHayvanlar.FindAsync(_t.Pamuk))!.Kilo); // kilo hayvana işlendi
    }
}
