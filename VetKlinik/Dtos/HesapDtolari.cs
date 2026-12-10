using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// POST /api/hesap/giris — .http dosyası ve Swagger'dan denemek için çerezle oturum açar
public class GirisDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", ErrorMessage = "Geçerli bir e-posta adresi girin (ör. ad@ornek.com).")]
    [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

public record KullaniciDto(string Id, string Email, string AdSoyad, List<string> Roller);
