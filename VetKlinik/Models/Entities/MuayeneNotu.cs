using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

public class MuayeneNotu
{
    public int Id { get; set; }

    // İki alan da formdan gelmez; servis randevudan doldurur
    public int RandevuId { get; set; }
    public int VeterinererId { get; set; }

    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string? Teshis { get; set; }

    [StringLength(1000, ErrorMessage = "Bulgular en fazla 1000 karakter olabilir.")]
    [Display(Name = "Bulgular")]
    public string? Bulgular { get; set; }

    [StringLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(1000, ErrorMessage = "Reçete / öneri en fazla 1000 karakter olabilir.")]
    [Display(Name = "Reçete ve Öneriler")]
    public string? ReceteVeOneri { get; set; }

    [Range(0.01, 999.99, ErrorMessage = "Kilo 0.01 ile 999.99 arasında olmalıdır.")]
    [Display(Name = "Ölçülen Kilo (kg)")]
    public decimal? KiloOlcumu { get; set; }

    public DateTime OlusturulmaTarihi { get; set; }

    public Randevu Randevu { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
}
