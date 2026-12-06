using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

// Randevu alma formu (üye sihirbazı ve admin "randevu ekle" sayfası).
// Kurallar (müsaitlik, çakışma vb.) burada değil RandevuService/UygunlukService içindedir.
public class RandevuAlViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime? Tarih { get; set; }

    [Required(ErrorMessage = "Uygun saatlerden birini seçiniz.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    [Display(Name = "Saat")]
    public string? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notunuz (isteğe bağlı)")]
    public string? SahipNotu { get; set; }

    // Tarih + saat → randevu başlangıcı. Özellik değil metot: doğrulama sırasında MVC özellikleri okur,
    // saat boşken çağrılırsa hata verirdi. Yalnızca ModelState geçerliyse çağrılır.
    public DateTime BaslangicHesapla() => Tarih!.Value.Date + TimeOnly.ParseExact(Saat!, "HH:mm").ToTimeSpan();
}
