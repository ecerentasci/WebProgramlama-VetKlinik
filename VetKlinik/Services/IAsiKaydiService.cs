using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IAsiKaydiService
{
    Task<IEnumerable<AsiKaydi>> GetByHayvanIdAsync(int hayvanId);
    Task<IEnumerable<AsiKaydi>> GetByHayvanIdForUserAsync(int hayvanId, string userId);
    Task<AsiKaydi?> GetByIdAsync(int id);
    Task<AsiKaydi?> GetByIdForUserAsync(int id, string userId);
    Task CreateAsync(AsiKaydi kaydi);
    Task UpdateAsync(AsiKaydi kaydi);
    Task<bool> DeleteAsync(int id);
    Task<bool> DeleteForUserAsync(int id, string userId);
}
