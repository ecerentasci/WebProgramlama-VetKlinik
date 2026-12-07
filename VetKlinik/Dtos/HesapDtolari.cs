using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// POST /api/hesap/giris — .http dosyası ve Swagger'dan denemek için çerezle oturum açar
public class GirisDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

public record KullaniciDto(string Id, string Email, string AdSoyad, List<string> Roller);
