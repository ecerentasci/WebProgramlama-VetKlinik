using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

// MCP erişim anahtarları: oluşturma (düz anahtar yalnızca bu an döner), listeleme, iptal, doğrulama.
public interface IMcpAnahtarService
{
    Task<List<McpErisimAnahtari>> GetByUserIdAsync(string userId);

    // Başarılıysa Veri = düz anahtar (kullanıcıya bir kez gösterilir, veritabanına yazılmaz)
    Task<ServiceResult<string>> OlusturAsync(string userId, string ad);

    // Yalnızca kendi anahtarını iptal edebilir (IDOR koruması)
    Task<ServiceResult> IptalEtAsync(int id, string userId);

    // Authorization başlığındaki anahtarı doğrular; geçerliyse anahtar kaydını (User dahil) döner
    Task<McpErisimAnahtari?> DogrulaAsync(string anahtar);
}
