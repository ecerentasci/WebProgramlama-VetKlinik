using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IEvcilHayvanService
{
    Task<IEnumerable<EvcilHayvan>> GetAllAsync();
    Task<IEnumerable<EvcilHayvan>> GetByUserIdAsync(string userId);
    Task<EvcilHayvan?> GetByIdAsync(int id);
    Task<EvcilHayvan?> GetByIdForUserAsync(int id, string userId);
    Task CreateAsync(EvcilHayvan hayvan);
    Task UpdateAsync(EvcilHayvan hayvan);
    Task<bool> DeleteAsync(int id);
    Task<bool> DeleteForUserAsync(int id, string userId);
}
