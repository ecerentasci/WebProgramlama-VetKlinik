using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data;

public class AppUser : IdentityUser
{
    public string? Ad { get; set; }
    public string? Soyad { get; set; }
    public string? Telefon { get; set; }
}
