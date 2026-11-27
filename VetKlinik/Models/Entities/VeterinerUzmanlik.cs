namespace VetKlinik.Models.Entities;

public class VeterinerUzmanlik
{
    public int VeterinererId { get; set; }
    public int UzmanlikAlaniId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;
    public UzmanlikAlani UzmanlikAlani { get; set; } = null!;
}
