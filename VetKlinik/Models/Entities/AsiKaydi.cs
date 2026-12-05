using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan seçimi zorunludur.")]
    [Display(Name = "Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı maksimum 100 karakter olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    [CustomValidation(typeof(AsiKaydi), nameof(ValidateYapildigiTarih))]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi (İsteğe bağlı)")]
    [CustomValidation(typeof(AsiKaydi), nameof(ValidateSonrakiDozTarihi))]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Not maksimum 500 karakter olmalıdır.")]
    [Display(Name = "Not")]
    public string? Not { get; set; }

    public DateTime OlusturulmaTarihi { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public static ValidationResult ValidateYapildigiTarih(DateTime yapildigiTarih, ValidationContext context)
    {
        if (yapildigiTarih > DateTime.Today)
        {
            return new ValidationResult("Aşı yapılış tarihi bugünden sonra olamaz.");
        }
        return ValidationResult.Success!;
    }

    public static ValidationResult ValidateSonrakiDozTarihi(DateTime? sonrakiDozTarihi, ValidationContext context)
    {
        var kaydi = context.ObjectInstance as AsiKaydi;
        if (sonrakiDozTarihi.HasValue && kaydi != null && sonrakiDozTarihi.Value <= kaydi.YapildigiTarih)
        {
            return new ValidationResult("Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
        }
        return ValidationResult.Success!;
    }
}
