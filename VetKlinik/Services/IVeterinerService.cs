using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IVeterinerService
{
    Task<IEnumerable<Veteriner>> GetAllAsync();
    Task<IEnumerable<Veteriner>> GetByKlinikIdAsync(int klinikId);
    Task<Veteriner?> GetByIdAsync(int id);
    Task<List<Veteriner>> GetByHizmetIdAsync(int hizmetId); // randevu sihirbazı: hizmeti verebilen hekimler
    Task CreateAsync(Veteriner veteriner);
    Task UpdateAsync(Veteriner veteriner);
    Task<bool> DeleteAsync(int id);
}
