namespace VetKlinik.Models.Entities;

public class Hizmet
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool Aktif { get; set; } = true;

    public Klinik Klinik { get; set; } = null!;
    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];
}
