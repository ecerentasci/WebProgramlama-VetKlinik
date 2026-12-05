using System.ComponentModel.DataAnnotations;
using VetKlinik.Data;

namespace VetKlinik.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Sahip seçimi zorunludur.")]
    [Display(Name = "Sahip")]
    public string SahipId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Ad maksimum 50 karakter olmalıdır.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan türü zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür maksimum 50 karakter olmalıdır.")]
    [Display(Name = "Tür (Köpek, Kedi vb.)")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Irk maksimum 50 karakter olmalıdır.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    [CustomValidation(typeof(EvcilHayvan), nameof(ValidateDogumTarihi))]
    public DateTime DogumTarihi { get; set; }

    [Range(0.1, 500, ErrorMessage = "Kilo 0.1 kg ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Required(ErrorMessage = "Cinsiyet seçimi zorunludur.")]
    [Display(Name = "Cinsiyet")]
    public Cinsiyet Cinsiyet { get; set; }

    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    public DateTime OlusturulmaTarihi { get; set; }

    public AppUser Sahip { get; set; } = null!;
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];

    public static ValidationResult ValidateDogumTarihi(DateTime dogumTarihi, ValidationContext context)
    {
        if (dogumTarihi > DateTime.Today)
        {
            return new ValidationResult("Doğum tarihi bugünden sonra olamaz.");
        }
        return ValidationResult.Success!;
    }
}
