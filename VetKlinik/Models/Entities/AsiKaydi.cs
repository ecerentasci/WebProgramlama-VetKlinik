namespace VetKlinik.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Not { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;
}
