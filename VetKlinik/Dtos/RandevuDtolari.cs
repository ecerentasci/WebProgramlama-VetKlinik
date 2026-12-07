using System.ComponentModel.DataAnnotations;
using VetKlinik.Models.Entities;

namespace VetKlinik.Dtos;

public record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string HayvanAdi,
    int HizmetId,
    string HizmetAdi,
    int VeterinerId,
    string VeterinerAdi,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    RandevuDurumu Durum,
    string? RedNedeni,
    string? SahipNotu);

// POST /api/randevular gövdesi. Doğrulama hatasında [ApiController] otomatik 400 ValidationProblem döner.
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? SahipNotu { get; set; }
}

// PUT /api/randevular/{id}/durum gövdesi: Onaylandi, Reddedildi, Tamamlandi veya IptalEdildi
public class RandevuDurumDto
{
    [Required(ErrorMessage = "Yeni durum zorunludur.")]
    public RandevuDurumu? Durum { get; set; }

    [StringLength(500, ErrorMessage = "Red nedeni en fazla 500 karakter olabilir.")]
    public string? RedNedeni { get; set; }
}
