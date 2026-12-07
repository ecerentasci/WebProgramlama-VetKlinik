namespace VetKlinik.Dtos;

// Hizmet bazında rapor satırı. Ciro yalnızca Onaylandı + Tamamlandı randevulardan hesaplanır.
public record HizmetOzetDto(int HizmetId, string HizmetAdi, int ToplamRandevu, int GerceklesenRandevu, decimal Ciro);
