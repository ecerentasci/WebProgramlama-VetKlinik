using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Klinik adı 2-100 karakter arasında olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250, ErrorMessage = "Adres maksimum 250 karakter olmalıdır.")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [RegularExpression(@"^0\d{3} ?\d{3} ?\d{2} ?\d{2}$", ErrorMessage = "Telefon 0XXX XXX XX XX biçiminde olmalıdır.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$", ErrorMessage = "Geçerli bir e-posta adresi girin (ör. ad@ornek.com).")]
    [StringLength(100, ErrorMessage = "E-posta maksimum 100 karakter olmalıdır.")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; } = [];
    public ICollection<Hizmet> Hizmetler { get; set; } = [];
    public ICollection<Veteriner> Veterinerler { get; set; } = [];
}
