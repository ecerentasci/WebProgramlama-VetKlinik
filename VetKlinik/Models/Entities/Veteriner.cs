using VetKlinik.Data;

namespace VetKlinik.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int KlinikId { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string? Unvan { get; set; }
    public string? Telefon { get; set; }
    public string? Biyografi { get; set; }

    public AppUser User { get; set; } = null!;
    public Klinik Klinik { get; set; } = null!;
    public ICollection<VeterinerUzmanlik> Uzmanliklar { get; set; } = [];
    public ICollection<VeterinerHizmet> Hizmetler { get; set; } = [];
    public ICollection<VeterinerMusaitlik> Musaitliklar { get; set; } = [];
    public ICollection<Randevu> Randevular { get; set; } = [];
    public ICollection<MuayeneNotu> MuayeneNotlari { get; set; } = [];
}
