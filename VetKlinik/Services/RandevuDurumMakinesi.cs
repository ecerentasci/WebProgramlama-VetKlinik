using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

// Randevu durum geçişleri (state machine). İzin verilen geçişler tek yerde tanımlıdır:
//   Bekliyor  -> Onaylandı / Reddedildi / İptal Edildi
//   Onaylandı -> Tamamlandı / İptal Edildi
// Reddedildi, İptal Edildi ve Tamamlandı son durumlardır; buradan başka duruma geçilemez.
public static class RandevuDurumMakinesi
{
    private static readonly Dictionary<RandevuDurumu, RandevuDurumu[]> Gecisler = new()
    {
        [RandevuDurumu.Bekliyor] = [RandevuDurumu.Onaylandi, RandevuDurumu.Reddedildi, RandevuDurumu.IptalEdildi],
        [RandevuDurumu.Onaylandi] = [RandevuDurumu.Tamamlandi, RandevuDurumu.IptalEdildi]
    };

    public static bool GecisGecerliMi(RandevuDurumu mevcut, RandevuDurumu yeni)
    {
        return Gecisler.TryGetValue(mevcut, out var izinliler) && izinliler.Contains(yeni);
    }

    // Çakışma kontrolünde sayılan durumlar: reddedilen/iptal edilen randevular saati boşaltır
    public static bool SaatiDolduruyor(RandevuDurumu durum)
    {
        return durum == RandevuDurumu.Bekliyor || durum == RandevuDurumu.Onaylandi;
    }

    public static string Ad(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => durum.ToString()
    };
}
