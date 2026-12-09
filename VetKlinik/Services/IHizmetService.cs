using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IHizmetService
{
    Task<IEnumerable<Hizmet>> GetAllAsync();
    Task<Hizmet?> GetByIdAsync(int id);
    Task<Hizmet?> GetDetayAsync(int id); // admin detay sayfası: klinik ve hizmeti veren hekimlerle
    Task<Hizmet> CreateAsync(Hizmet hizmet);
    Task<Hizmet> UpdateAsync(Hizmet hizmet);
    Task<bool> DeleteAsync(int id);
}
