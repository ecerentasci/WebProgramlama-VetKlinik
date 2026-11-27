namespace VetKlinik.Models.Entities;

public class UzmanlikAlani
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;

    public ICollection<VeterinerUzmanlik> VeterinerUzmanliklar { get; set; } = [];
}
