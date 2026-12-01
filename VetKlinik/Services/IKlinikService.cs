using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IKlinikService
{
    Task<IEnumerable<Klinik>> GetAllAsync();
    Task<Klinik?> GetByIdAsync(int id);
    Task<Klinik> CreateAsync(Klinik klinik);
    Task<Klinik> UpdateAsync(Klinik klinik);
    Task<bool> DeleteAsync(int id);
}
