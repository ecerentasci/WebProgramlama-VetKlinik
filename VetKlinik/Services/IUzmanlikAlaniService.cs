using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IUzmanlikAlaniService
{
    Task<IEnumerable<UzmanlikAlani>> GetAllAsync();
    Task<UzmanlikAlani?> GetByIdAsync(int id);
    Task<UzmanlikAlani> CreateAsync(UzmanlikAlani uzmanlikAlani);
    Task<UzmanlikAlani> UpdateAsync(UzmanlikAlani uzmanlikAlani);
    Task<bool> DeleteAsync(int id);
}
