using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

// Profilim sayfasındaki bilgi formu. E-posta (kullanıcı adı) burada değiştirilmez.
public class ProfilViewModel
{
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Ad gereklidir")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad gereklidir")]
    [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [RegularExpression(@"^05\d{2} ?\d{3} ?\d{2} ?\d{2}$", ErrorMessage = "Telefon 05XX XXX XX XX biçiminde olmalıdır.")]
    [StringLength(15, ErrorMessage = "Telefon en fazla 15 karakter olabilir")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }
}
