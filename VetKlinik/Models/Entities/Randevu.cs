using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

// Randevu formdan doğrudan bağlanmaz: form RandevuAlViewModel'dir, kaydı RandevuService oluşturur.
public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public int VeterinererId { get; set; }
    public int HizmetId { get; set; }
    public DateTime BaslangicZamani { get; set; }

    // Başlangıç + hizmet süresi (servis hesaplar)
    public DateTime BitisZamani { get; set; }

    // Kayıt anındaki hizmet ücretinin kopyası: hizmetin ücreti sonradan değişse de randevu etkilenmez
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    public string? RedNedeni { get; set; }

    [StringLength(500)]
    public string? SahipNotu { get; set; }

    public DateTime OlusturulmaTarihi { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
    public MuayeneNotu? MuayeneNotu { get; set; }
}
