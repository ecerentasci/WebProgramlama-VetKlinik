using VetKlinik.Data;

namespace VetKlinik.Models.Entities;

public class McpErisimAnahtari
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public DateTime OlusturulmaTarihi { get; set; }
    public DateTime? SonKullanilmaTarihi { get; set; }
    public bool IptalEdildi { get; set; } = false;

    public AppUser User { get; set; } = null!;
}
