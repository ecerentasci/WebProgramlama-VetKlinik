using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IKlinikCalismaSaatiService
{
    Task<List<KlinikCalismaSaati>> GetByKlinikIdAsync(int klinikId);
    Task<KlinikCalismaSaati?> GetByIdAsync(int id, int klinikId);

    // Kayıttan önce iş kurallarını denetler; boş liste = kurallar sağlanıyor
    Task<List<string>> KuralHatalariAsync(KlinikCalismaSaati saat);

    Task CreateAsync(KlinikCalismaSaati saat);
    Task<bool> UpdateAsync(KlinikCalismaSaati saat);
    Task<bool> DeleteAsync(int id, int klinikId);
}
