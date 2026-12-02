using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IVeterinerMusaitlikService
{
    Task<IEnumerable<VeterinerMusaitlik>> GetByVeterinerIdAsync(int veterinerId);
    Task<VeterinerMusaitlik?> GetByIdAsync(int id);
    Task CreateAsync(VeterinerMusaitlik musaitlik);
    Task UpdateAsync(VeterinerMusaitlik musaitlik);
    Task<bool> DeleteAsync(int id);
}
