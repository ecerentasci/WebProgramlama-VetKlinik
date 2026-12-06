using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Entities;

// Enum'lar veritabanında sayı olarak saklanır; ekranda Display adı gösterilir.
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2,
    [Display(Name = "İptal Edildi")] IptalEdildi = 3,
    [Display(Name = "Tamamlandı")] Tamamlandi = 4
}

public enum Cinsiyet
{
    [Display(Name = "Erkek")] Erkek = 0,
    [Display(Name = "Dişi")] Disi = 1
}
