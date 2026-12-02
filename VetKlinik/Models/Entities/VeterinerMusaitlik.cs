using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Display(Name = "Veteriner")]
    public int VeterinererId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    [DataType(DataType.Time)]
    public TimeOnly BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    [DataType(DataType.Time)]
    public TimeOnly BitisSaati { get; set; }

    public Veteriner Veteriner { get; set; } = null!;
}
