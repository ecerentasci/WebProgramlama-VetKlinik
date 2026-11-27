namespace VetKlinik.Models.Entities;

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public int VeterinererId { get; set; }
    public int HizmetId { get; set; }
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    public string? RedNedeni { get; set; }
    public string? SahipNotu { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
    public MuayeneNotu? MuayeneNotu { get; set; }
}
