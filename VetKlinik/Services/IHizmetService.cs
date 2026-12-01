using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IHizmetService
{
    Task<IEnumerable<Hizmet>> GetAllAsync();
    Task<Hizmet?> GetByIdAsync(int id);
    Task<Hizmet> CreateAsync(Hizmet hizmet);
    Task<Hizmet> UpdateAsync(Hizmet hizmet);
    Task<bool> DeleteAsync(int id);
}
