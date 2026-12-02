using System.ComponentModel.DataAnnotations;
using VetKlinik.Data;

namespace VetKlinik.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kullanıcı seçimi zorunludur.")]
    [Display(Name = "Kullanıcı")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ad 2-50 karakter arasında olmalıdır.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyadı zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyadı 2-50 karakter arasında olmalıdır.")]
    [Display(Name = "Soyadı")]
    public string Soyad { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Unvan maksimum 100 karakter olmalıdır.")]
    [Display(Name = "Unvan (Doktor, Uzman vb.)")]
    public string? Unvan { get; set; }

    [Phone(ErrorMessage = "Lütfen geçerli bir telefon numarası giriniz.")]
    [StringLength(15, ErrorMessage = "Telefon maksimum 15 karakter olmalıdır.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [StringLength(500, ErrorMessage = "Biyografi maksimum 500 karakter olmalıdır.")]
    [Display(Name = "Biyografi")]
    public string? Biyografi { get; set; }

    public AppUser User { get; set; } = null!;
    public Klinik Klinik { get; set; } = null!;
    public ICollection<VeterinerUzmanlik> Uzmanliklar { get; set; } = [];
    public ICollection<VeterinerHizmet> Hizmetler { get; set; } = [];
    public ICollection<VeterinerMusaitlik> Musaitliklar { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];
    public ICollection<MuayeneNotu> MuayeneNotlari { get; set; } = [];
}
