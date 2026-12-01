using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı adı 2-100 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanı Adı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<VeterinerUzmanlik> VeterinerUzmanliklar { get; set; } = [];
}
