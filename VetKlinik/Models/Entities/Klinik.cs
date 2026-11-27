namespace VetKlinik.Models.Entities;

public class Klinik
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Adres { get; set; } = string.Empty;
    public string Telefon { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool Aktif { get; set; } = true;

    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; } = [];
    public ICollection<Hizmet> Hizmetler { get; set; } = [];
    public ICollection<Veteriner> Veterinerler { get; set; } = [];
}
