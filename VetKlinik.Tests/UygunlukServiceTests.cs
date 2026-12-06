using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Tests;

// Randevu zamanı kuralları: süre, müsaitlik, klinik saatleri, çakışma, geçmiş zaman
public class UygunlukServiceTests : IDisposable
{
    private readonly TestOrtami _t = new();
    public void Dispose() => _t.Dispose();

    private static DateTime Sali(int saat, int dakika = 0) => TestOrtami.Sali.AddHours(saat).AddMinutes(dakika);

    [Fact]
    public async Task Bos_saat_uygundur()
    {
        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(10));

        Assert.True(sonuc.Basarili);
    }

    [Fact]
    public async Task Ayni_hekimin_ayni_saatteki_randevusuyla_cakisir_ve_en_yakin_bos_saat_onerilir()
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, Sali(10)); // 10:00-10:15

        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(10));

        Assert.Equal(HataTuru.Cakisma, sonuc.Tur);
        Assert.Contains("Dr. Ali Ak 10:00-10:15", sonuc.Hata);
        Assert.Contains("En yakın boş saat 10:15", sonuc.Hata);
    }

    [Theory]
    [InlineData(10, 45)] // Muayene 10:45-11:00, mevcut Kısırlaştırma 10:00-11:00 içinde
    [InlineData(9, 50)]  // Muayene 09:50-10:05, mevcudun başlangıcını kesiyor
    public async Task Hizmet_suresi_hesaba_katilarak_kismi_kesisme_de_cakismadir(int saat, int dakika)
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Kisirlastirma, Sali(10)); // 10:00-11:00

        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(saat, dakika));

        Assert.Equal(HataTuru.Cakisma, sonuc.Tur);
    }

    [Fact]
    public async Task Uc_uca_gelen_randevular_cakismaz()
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, Sali(10)); // 10:00-10:15

        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(10, 15));

        Assert.True(sonuc.Basarili);
    }

    [Theory]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    public async Task Reddedilen_veya_iptal_edilen_randevu_saati_bosaltir(RandevuDurumu durum)
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, Sali(10), durum);

        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(10));

        Assert.True(sonuc.Basarili);
    }

    [Fact]
    public async Task Ayni_hayvan_ayni_saatte_baska_hekimde_de_randevu_alamaz()
    {
        _t.RandevuEkle(_t.Pamuk, _t.VetAli, _t.Muayene, Sali(14));

        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetCan, _t.Muayene, _t.Pamuk, Sali(14));

        Assert.Equal(HataTuru.Cakisma, sonuc.Tur);
        Assert.Contains("Pamuk", sonuc.Hata);
    }

    [Fact]
    public async Task Hekimin_musaitlik_araligina_tamamen_sigmayan_randevu_reddedilir()
    {
        // Dr. Ali 17:00'ye kadar çalışıyor: 16:45 muayene (bitiş 17:00) sığar, 16:50 (bitiş 17:05) sığmaz
        var sigar = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(16, 45));
        var sigmaz = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, Sali(16, 50));

        Assert.True(sigar.Basarili);
        Assert.Equal(HataTuru.Gecersiz, sigmaz.Tur);
        Assert.Contains("09:00-17:00", sigmaz.Hata);
    }

    [Fact]
    public async Task Hekimin_calismadigi_gun_reddedilir()
    {
        // Dr. Can yalnızca Salı çalışıyor; Çarşamba denenir
        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetCan, _t.Muayene, _t.Pamuk, Sali(14).AddDays(1));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Tur);
        Assert.Contains("çalışmıyor", sonuc.Hata);
    }

    [Fact]
    public async Task Klinigin_kapali_oldugu_gun_reddedilir()
    {
        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, TestOrtami.Cumartesi.AddHours(10));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Tur);
        Assert.Contains("kapalı", sonuc.Hata);
    }

    [Fact]
    public async Task Hekim_musait_olsa_bile_klinik_kapanis_saatinden_sonrasi_reddedilir()
    {
        // Dr. Can 19:00'a kadar müsait ama klinik 18:00'de kapanıyor
        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetCan, _t.Muayene, _t.Pamuk, Sali(18));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Tur);
        Assert.Contains("Klinik", sonuc.Hata);
    }

    [Fact]
    public async Task Gecmis_zamana_randevu_alinamaz()
    {
        // Şimdi Pazartesi 12:00; aynı gün 10:00 geçmişte kaldı
        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetAli, _t.Muayene, _t.Pamuk, TestOrtami.Simdi.Date.AddHours(10));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Tur);
        Assert.Contains("Geçmiş", sonuc.Hata);
    }

    [Fact]
    public async Task Hekim_vermedigi_hizmet_icin_secilemez()
    {
        var sonuc = await _t.Uygunluk.KontrolEtAsync(_t.VetCan, _t.DisTemizligi, _t.Pamuk, Sali(14));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Tur);
        Assert.Contains("vermiyor", sonuc.Hata);
    }

    [Fact]
    public async Task Uygun_saatler_15_dakika_adimla_uretilir_ve_dolu_saat_cikarilir()
    {
        var tarih = DateOnly.FromDateTime(TestOrtami.Sali);

        var bos = await _t.Uygunluk.UygunSaatlerAsync(_t.VetAli, _t.Muayene, tarih);
        Assert.Equal(new TimeOnly(9, 0), bos.First());
        Assert.Equal(new TimeOnly(16, 45), bos.Last()); // 16:45 + 15 dk = 17:00
        Assert.Equal(32, bos.Count);                    // 8 saat × 4

        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, Sali(10));
        var dolu = await _t.Uygunluk.UygunSaatlerAsync(_t.VetAli, _t.Muayene, tarih);
        Assert.DoesNotContain(new TimeOnly(10, 0), dolu);
        Assert.Contains(new TimeOnly(10, 15), dolu);
        Assert.Equal(31, dolu.Count);
    }

    [Fact]
    public async Task Uzun_hizmette_bitisi_dolu_saate_tasan_baslangiclar_cikarilir()
    {
        _t.RandevuEkle(_t.Karabas, _t.VetAli, _t.Muayene, Sali(10)); // 10:00-10:15

        var saatler = await _t.Uygunluk.UygunSaatlerAsync(_t.VetAli, _t.Kisirlastirma, DateOnly.FromDateTime(TestOrtami.Sali));

        Assert.Contains(new TimeOnly(9, 0), saatler);         // 09:00-10:00 sığar
        Assert.DoesNotContain(new TimeOnly(9, 15), saatler);  // 09:15-10:15 kesişir
        Assert.DoesNotContain(new TimeOnly(10, 0), saatler);
        Assert.Contains(new TimeOnly(10, 15), saatler);
        Assert.Equal(new TimeOnly(16, 0), saatler.Last());    // 16:00 + 60 dk = 17:00
    }

    [Fact]
    public async Task Bugunun_gecmis_saatleri_listelenmez()
    {
        var saatler = await _t.Uygunluk.UygunSaatlerAsync(_t.VetAli, _t.Muayene, DateOnly.FromDateTime(TestOrtami.Simdi));

        Assert.Equal(new TimeOnly(12, 15), saatler.First()); // şimdi 12:00
    }

    [Fact]
    public void Kesisim_formulu()
    {
        var on = new DateTime(2030, 1, 8, 10, 0, 0);

        Assert.True(UygunlukService.Cakisiyor(on, on.AddMinutes(30), on.AddMinutes(15), on.AddMinutes(45)));
        Assert.False(UygunlukService.Cakisiyor(on, on.AddMinutes(15), on.AddMinutes(15), on.AddMinutes(30)));
    }
}
