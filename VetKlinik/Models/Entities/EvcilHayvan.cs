using VetKlinik.Data;

namespace VetKlinik.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }
    public string SahipId { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string? Irk { get; set; }
    public DateTime DogumTarihi { get; set; }
    public decimal? Kilo { get; set; }
    public Cinsiyet Cinsiyet { get; set; }
    public string? FotografYolu { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }

    public AppUser Sahip { get; set; } = null!;
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];
}
