using VetKlinik.Dtos;

namespace VetKlinik.Services;

// Yönetim raporları (yalnızca Admin kullanır)
public interface IRaporService
{
    // Hizmet türüne göre randevu sayısı ve ciro. Tarihler isteğe bağlı, ikisi de gün olarak dahildir.
    Task<List<HizmetOzetDto>> HizmetOzetAsync(DateTime? baslangic, DateTime? bitis);
}
