namespace VetKlinik.Services;

public enum AsiDurumu
{
    SonrakiDozYok,
    Planlandi,
    Yaklasiyor,
    Gecikmis
}

// "Yaklaşan" ve "gecikmiş" aşı tanımı tek yerde: MVC, API ve MCP aynı kuralı kullanır.
public static class AsiTakvimi
{
    public const int YaklasanGunSayisi = 30;

    public static AsiDurumu DurumHesapla(DateTime? sonrakiDozTarihi, DateTime bugun)
    {
        if (sonrakiDozTarihi == null) return AsiDurumu.SonrakiDozYok;
        if (sonrakiDozTarihi.Value.Date < bugun.Date) return AsiDurumu.Gecikmis;
        if (sonrakiDozTarihi.Value.Date <= bugun.Date.AddDays(YaklasanGunSayisi)) return AsiDurumu.Yaklasiyor;
        return AsiDurumu.Planlandi;
    }
}
