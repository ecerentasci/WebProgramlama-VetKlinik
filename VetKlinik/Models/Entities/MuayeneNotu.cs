namespace VetKlinik.Models.Entities;

public class MuayeneNotu
{
    public int Id { get; set; }
    public int RandevuId { get; set; }
    public int VeterinererId { get; set; }
    public string? Tesisler { get; set; }
    public string? Bulguveya { get; set; }
    public string? Tedavi { get; set; }
    public string? ReçeteVeÖneri { get; set; }
    public decimal? KiloOlcumu { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }

    public Randevu Randevu { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
}
