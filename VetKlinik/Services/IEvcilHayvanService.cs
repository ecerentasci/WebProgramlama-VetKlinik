using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public interface IEvcilHayvanService
{
    // Üye işlemleri — hepsi sahiplik filtresiyle çalışır (IDOR koruması)
    Task<List<EvcilHayvan>> GetByUserIdAsync(string userId);
    Task<EvcilHayvan?> GetByIdForUserAsync(int id, string userId);
    Task<ServiceResult> UpdateForUserAsync(EvcilHayvan hayvan, string userId);
    Task<ServiceResult> DeleteForUserAsync(int id, string userId);

    // Veteriner — yalnızca kendisine randevu almış hayvanları görebilir
    Task<EvcilHayvan?> GetByIdForVeterinerAsync(int id, string veterinerUserId);

    // Admin işlemleri — filtre yok
    Task<List<EvcilHayvan>> GetAllAsync();
    Task<(List<EvcilHayvan> Liste, int Toplam)> AraAsync(string? arama, int sayfa, int sayfaBoyutu);
    Task<EvcilHayvan?> GetByIdAsync(int id);
    Task<ServiceResult> UpdateAsync(EvcilHayvan hayvan);
    Task<ServiceResult> DeleteAsync(int id);

    Task CreateAsync(EvcilHayvan hayvan);

    // Aynı sahibin aynı adda başka hayvanı var mı (düzenlemede kaydın kendisi hariç)
    Task<bool> AyniIsimVarMiAsync(string sahipId, string ad, int haricId = 0);
}
