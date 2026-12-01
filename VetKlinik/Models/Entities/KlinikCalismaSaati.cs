using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

public class KlinikCalismaSaati
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    [DataType(DataType.Time)]
    public TimeOnly AciliseSaati { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    [DataType(DataType.Time)]
    public TimeOnly KapanisSaati { get; set; }

    [Display(Name = "Kapalı")]
    public bool Kapali { get; set; } = false;

    public Klinik Klinik { get; set; } = null!;
}
