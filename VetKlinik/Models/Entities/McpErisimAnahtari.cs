using System.ComponentModel.DataAnnotations;
using VetKlinik.Data;

namespace VetKlinik.Models.Entities;

// Kullanıcının MCP istemcisine (Inspector, Claude Desktop, VS Code) verdiği kişisel erişim anahtarı.
// Anahtarın kendisi saklanmaz: yalnızca SHA-256 hash'i tutulur, düz anahtar oluşturulduğu an bir kez gösterilir.
public class McpErisimAnahtari
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    // SHA-256 (64 karakter hex). Doğrulamada gelen anahtarın hash'i bu sütunda aranır (unique index).
    [StringLength(64)]
    public string Hash { get; set; } = string.Empty;

    // Anahtarın ilk birkaç karakteri (ör. "vk_3fA9"): listede hangi anahtar olduğunu tanımak için
    [StringLength(12)]
    public string Onek { get; set; } = string.Empty;

    [Required(ErrorMessage = "Anahtar adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Anahtar adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Anahtar adı")]
    public string Ad { get; set; } = string.Empty;

    public DateTime OlusturulmaTarihi { get; set; }
    public DateTime? SonKullanilmaTarihi { get; set; }
    public bool IptalEdildi { get; set; } = false;

    public AppUser User { get; set; } = null!;
}
