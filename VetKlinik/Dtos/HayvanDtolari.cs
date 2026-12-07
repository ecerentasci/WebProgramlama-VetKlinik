namespace VetKlinik.Dtos;

public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateTime DogumTarihi, decimal? Kilo, string Cinsiyet);

// Durum: SonrakiDozYok / Planlandi / Yaklasiyor / Gecikmis (kural: Services/AsiTakvimi)
public record AsiDto(int Id, string AsiAdi, DateTime YapildigiTarih, DateTime? SonrakiDozTarihi, string Durum, string? Not);

// GET /api/evcilhayvanlar/{id}/asilar
public record AsiOzetiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasanlar);
