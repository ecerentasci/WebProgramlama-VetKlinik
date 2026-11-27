namespace VetKlinik.Models.Entities;

public class KlinikCalismaSaati
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public DayOfWeek Gun { get; set; }
    public TimeOnly AciliseSaati { get; set; }
    public TimeOnly KapanisSaati { get; set; }
    public bool Kapali { get; set; } = false;

    public Klinik Klinik { get; set; } = null!;
}
