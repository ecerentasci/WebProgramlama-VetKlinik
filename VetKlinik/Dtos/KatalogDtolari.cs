using System.Text.Json.Serialization;

namespace VetKlinik.Dtos;

// Herkese açık bilgiler: hizmetler, hekimler, uygun saatler

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(
    int Id,
    string TamAd,
    string? Unvan,
    string Klinik,
    List<string> Uzmanliklar,
    List<HizmetKisaDto> Hizmetler);

public record HizmetKisaDto(int Id, string Ad);

// GET /api/uygunluk → o gün o hizmet için boş saati olan hekimler. Saatler "HH:mm" biçiminde.
// doluSaatler=true istenirse dolu saatler nedeniyle eklenir; istenmezse alan JSON'a hiç yazılmaz (eski cevap aynı kalır).
public record UygunHekimDto(int VeterinerId, string TamAd, List<string> Saatler,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<DoluSaatDto>? DoluSaatler = null);

public record DoluSaatDto(string Saat, string Mesaj);
