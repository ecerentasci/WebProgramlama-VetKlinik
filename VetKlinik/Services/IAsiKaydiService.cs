using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IAsiKaydiService
{
    // Üye işlemleri — hayvan kullanıcıya ait değilse Bulunamadi döner (IDOR koruması)
    Task<List<AsiKaydi>> GetByHayvanIdForUserAsync(int hayvanId, string userId);
    Task<AsiKaydi?> GetByIdForUserAsync(int id, string userId);
    Task<ServiceResult> CreateForUserAsync(AsiKaydi kaydi, string userId);
    Task<ServiceResult> UpdateForUserAsync(AsiKaydi kaydi, string userId);
    Task<ServiceResult> DeleteForUserAsync(int id, string userId);

    // Veteriner — yalnızca kendisine randevu almış hayvanlara aşı ekleyebilir
    Task<ServiceResult> CreateForVeterinerAsync(AsiKaydi kaydi, string veterinerUserId);

    // Admin işlemleri
    Task<List<AsiKaydi>> AraAsync(string? arama);
    Task<AsiKaydi?> GetByIdAsync(int id);
    Task<ServiceResult> CreateAsync(AsiKaydi kaydi);
    Task<ServiceResult> UpdateAsync(AsiKaydi kaydi);
    Task<ServiceResult> DeleteAsync(int id);
}
