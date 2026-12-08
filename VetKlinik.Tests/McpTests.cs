using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// MCP erişim anahtarları ve MCP araçları: kullanıcıya özel veri, veri yazan araç, iptal edilen anahtar
public class McpTests : IDisposable
{
    private readonly TestOrtami _t = new();
    public void Dispose() => _t.Dispose();

    [Fact]
    public async Task Anahtar_duz_metin_saklanmaz_hash_ile_dogrulanir()
    {
        var sonuc = await _t.McpAnahtarlari.OlusturAsync(TestOrtami.UyeA, "Inspector");
        var anahtar = sonuc.Veri!;

        var kayit = await _t.Context.McpErisimAnahtarlari.SingleAsync();
        Assert.StartsWith("vk_", anahtar);
        Assert.NotEqual(anahtar, kayit.Hash);
        Assert.Equal(McpAnahtarService.HashHesapla(anahtar), kayit.Hash);

        var dogrulanan = await _t.McpAnahtarlari.DogrulaAsync(anahtar);
        Assert.Equal(TestOrtami.UyeA, dogrulanan!.UserId);
        Assert.NotNull(dogrulanan.SonKullanilmaTarihi);
        Assert.Null(await _t.McpAnahtarlari.DogrulaAsync(anahtar + "x"));
    }

    [Fact]
    public async Task Iptal_edilen_anahtar_calismaz_ve_baskasi_iptal_edemez()
    {
        var anahtar = (await _t.McpAnahtarlari.OlusturAsync(TestOrtami.UyeA, "Dizüstü")).Veri!;
        var id = (await _t.Context.McpErisimAnahtarlari.SingleAsync()).Id;

        Assert.Equal(HataTuru.Bulunamadi, (await _t.McpAnahtarlari.IptalEtAsync(id, TestOrtami.UyeB)).Tur);
        Assert.NotNull(await _t.McpAnahtarlari.DogrulaAsync(anahtar));

        Assert.True((await _t.McpAnahtarlari.IptalEtAsync(id, TestOrtami.UyeA)).Basarili);
        Assert.Null(await _t.McpAnahtarlari.DogrulaAsync(anahtar));
    }

    [Fact]
    public async Task Asi_takvimi_siradaki_asiyi_soyler()
    {
        _t.Context.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = _t.Pamuk, AsiAdi = "Kuduz",
            YapildigiTarih = TestOrtami.Simdi.AddYears(-1).AddDays(10), SonrakiDozTarihi = TestOrtami.Simdi.Date.AddDays(10)
        });
        await _t.Context.SaveChangesAsync();

        var cevap = await _t.Araclar(TestOrtami.UyeA).AsiTakvimi("pamuk"); // büyük/küçük harf fark etmez

        Assert.Contains("Sıradaki aşı: Kuduz — 17.01.2030 (10 gün sonra)", cevap);
    }

    [Fact]
    public async Task Baskasinin_hayvani_bulunamadi_olarak_gorunur()
    {
        var araclar = _t.Araclar(TestOrtami.UyeA);

        var adla = await araclar.AsiTakvimi("Karabaş");
        var idIle = await araclar.AsiTakvimi(_t.Karabas.ToString());
        var randevu = await araclar.RandevuOlustur("Karabaş", _t.Muayene, _t.VetAli, "2030-01-08T10:00");

        Assert.Contains("bulunamadı", adla);
        Assert.Contains("bulunamadı", idIle);
        Assert.Contains("bulunamadı", randevu);
        Assert.Equal(0, await _t.Context.Randevular.CountAsync());
    }

    [Fact]
    public async Task Randevu_olustur_bekliyor_durumunda_kayit_acar()
    {
        var cevap = await _t.Araclar(TestOrtami.UyeA).RandevuOlustur("Pamuk", _t.Muayene, _t.VetAli, "2030-01-08T10:00", "Kontrol");

        Assert.Contains("Randevu oluşturuldu", cevap);
        var r = await _t.Context.Randevular.SingleAsync();
        Assert.Equal(RandevuDurumu.Bekliyor, r.Durum);
        Assert.Equal("Kontrol", r.SahipNotu);
    }

    [Fact]
    public async Task Cakismada_neden_ve_alternatif_saatler_doner()
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(10));

        var cevap = await _t.Araclar(TestOrtami.UyeA).RandevuOlustur("Pamuk", _t.Muayene, _t.VetAli, "2030-01-08T10:00");

        Assert.Contains("Dr. Ali Ak 10:00-10:15 arasında başka bir randevuda", cevap);
        Assert.Contains("alternatif boş saatler", cevap);
        Assert.Contains("10:15", cevap);
        Assert.Equal(1, await _t.Context.Randevular.CountAsync());
    }

    [Fact]
    public async Task Randevularim_yalnizca_kullanicinin_randevularini_listeler()
    {
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(10));
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, TestOrtami.Sali.AddHours(11));

        var cevap = await _t.Araclar(TestOrtami.UyeA).Randevularim();

        Assert.Contains("Pamuk", cevap);
        Assert.DoesNotContain("Karabaş", cevap);
    }
}
