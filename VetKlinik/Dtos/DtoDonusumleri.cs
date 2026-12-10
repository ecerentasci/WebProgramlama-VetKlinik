using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Dtos;

// Entity → DTO dönüşümleri tek yerde. API ve MCP entity değil bunları döndürür:
// böylece parola hash'i, sahip bilgisi gibi alanlar ve döngüsel ilişkiler dışarı çıkmaz.
public static class DtoDonusumleri
{
    public static HizmetDto ToDto(this Hizmet h) => new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);

    public static VeterinerDto ToDto(this Veteriner v) => new(
        v.Id,
        v.TamAd,
        v.Unvan,
        v.Klinik?.Ad ?? "",
        v.Uzmanliklar.Select(u => u.UzmanlikAlani.Ad).OrderBy(a => a).ToList(),
        v.Hizmetler.Select(h => new HizmetKisaDto(h.HizmetId, h.Hizmet.Ad)).OrderBy(h => h.Ad).ToList());

    public static UygunHekimDto ToDto(this HekimUygunlugu u) =>
        new(u.VeterinerId, u.TamAd, u.Saatler.Select(s => s.ToString("HH:mm")).ToList(),
            u.DoluSaatler?.Select(d => new DoluSaatDto(d.Saat.ToString("HH:mm"), d.Mesaj)).ToList());

    public static EvcilHayvanDto ToDto(this EvcilHayvan h) =>
        new(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Cinsiyet.ToString());

    public static AsiDto ToDto(this AsiKaydi a, DateTime bugun) => new(
        a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi,
        AsiTakvimi.DurumHesapla(a.SonrakiDozTarihi, bugun).ToString(), a.Not);

    // Geçmiş: bütün aşılar (yeniden eskiye). Yaklaşanlar: sonraki dozu 30 gün içinde olan ya da gecikmiş olanlar.
    public static AsiOzetiDto AsiOzeti(this EvcilHayvan h, DateTime bugun)
    {
        var asilar = h.AsiKayitlari.Select(a => a.ToDto(bugun)).ToList();
        return new AsiOzetiDto(
            h.Id,
            h.Ad,
            asilar.OrderByDescending(a => a.YapildigiTarih).ToList(),
            asilar.Where(a => a.Durum is nameof(AsiDurumu.Yaklasiyor) or nameof(AsiDurumu.Gecikmis))
                  .OrderBy(a => a.SonrakiDozTarihi).ToList());
    }

    public static RandevuDto ToDto(this Randevu r) => new(
        r.Id,
        r.EvcilHayvanId,
        r.EvcilHayvan?.Ad ?? "",
        r.HizmetId,
        r.Hizmet?.Ad ?? "",
        r.VeterinererId,
        r.Veteriner?.TamAd ?? "",
        r.BaslangicZamani,
        r.BitisZamani,
        (int)(r.BitisZamani - r.BaslangicZamani).TotalMinutes,
        r.Ucret,
        r.Durum,
        r.RedNedeni,
        r.SahipNotu);
}
