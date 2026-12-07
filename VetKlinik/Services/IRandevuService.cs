using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

// Randevu oluşturma isteği. MVC formu, API DTO'su ve MCP aracı bu nesneye çevrilip servise verilir.
public record RandevuTalebi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic, string? SahipNotu);

// API ve MCP'deki randevu listesi filtreleri (hepsi isteğe bağlı)
public record RandevuFiltresi(RandevuDurumu? Durum = null, DateTime? Baslangic = null, DateTime? Bitis = null);

public interface IRandevuService
{
    // Üye — yalnızca kendi hayvanlarının randevuları (IDOR koruması)
    Task<List<Randevu>> GetByUserIdAsync(string userId);
    Task<Randevu?> GetByIdForUserAsync(int id, string userId);
    Task<ServiceResult<Randevu>> CreateForUserAsync(RandevuTalebi talep, string userId);

    // Veteriner — yalnızca kendisine alınmış randevular
    Task<Veteriner?> GetVeterinerByUserIdAsync(string userId);
    Task<List<Randevu>> GetByVeterinerUserIdAsync(string userId);
    Task<Randevu?> GetByIdForVeterinerAsync(int id, string userId);

    // Rol fark etmeksizin: kullanıcının görebildiği randevular.
    // Üye → kendi hayvanlarının, Veteriner → kendisine alınmış, Admin → hepsi. (API ve MCP kullanır)
    Task<List<Randevu>> FiltreleAsync(RandevuFiltresi filtre, string kullaniciId, bool adminMi);
    Task<Randevu?> GetErisilebilirAsync(int id, string kullaniciId, bool adminMi);

    // Admin
    Task<(List<Randevu> Liste, int Toplam)> AraAsync(RandevuDurumu? durum, string? arama, int sayfa, int sayfaBoyutu);
    Task<List<Randevu>> BugunkuRandevularAsync();
    Task<Randevu?> GetByIdAsync(int id);
    Task<ServiceResult<Randevu>> CreateAsync(RandevuTalebi talep);
    Task<ServiceResult> ZamanDegistirAsync(int id, int veterinerId, DateTime baslangic);
    Task<ServiceResult> DeleteAsync(int id);

    // Durum değişiklikleri. Yetki içeride kontrol edilir:
    //   onay / red / tamamlama → randevunun hekimi veya Admin
    //   iptal                  → hayvanın sahibi veya Admin
    // Yetkisi olmayan kullanıcıya Bulunamadi döner (kaydın varlığı da sızdırılmaz).
    Task<ServiceResult> OnaylaAsync(int id, string kullaniciId, bool adminMi);
    Task<ServiceResult> ReddetAsync(int id, string kullaniciId, bool adminMi, string? redNedeni);
    Task<ServiceResult> TamamlaAsync(int id, string kullaniciId, bool adminMi);
    Task<ServiceResult> IptalEtAsync(int id, string kullaniciId, bool adminMi);

    // Muayene notu — yalnızca tamamlanmış randevuya; randevunun hekimi veya Admin yazar
    Task<ServiceResult> MuayeneNotuKaydetAsync(int randevuId, MuayeneNotu not, string kullaniciId, bool adminMi);
}
