using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Randevu sihirbazının jQuery AJAX ile çağırdığı JSON uçları (üye ve admin formları kullanır).
// Saatler UygunlukService'ten gelir; randevu kaydedilirken aynı kurallar sunucuda tekrar kontrol edilir.
[Authorize(Roles = "Uye,Admin")]
public class UygunlukController : Controller
{
    private readonly IUygunlukService _uygunluk;
    private readonly IVeterinerService _veterinerService;
    private readonly IEvcilHayvanService _hayvanService;

    public UygunlukController(IUygunlukService uygunluk, IVeterinerService veterinerService, IEvcilHayvanService hayvanService)
    {
        _uygunluk = uygunluk;
        _veterinerService = veterinerService;
        _hayvanService = hayvanService;
    }

    // GET /Uygunluk/Veterinerler?hizmetId=1 → [{ id, ad }]
    public async Task<IActionResult> Veterinerler(int hizmetId)
    {
        var liste = await _veterinerService.GetByHizmetIdAsync(hizmetId);
        return Json(liste.Select(v => new { id = v.Id, ad = v.TamAd }));
    }

    // GET /Uygunluk/Saatler?veterinerId=1&hizmetId=1&tarih=2026-12-08&hayvanId=1 → ["09:00", "09:15", ...]
    public async Task<IActionResult> Saatler(int veterinerId, int hizmetId, DateOnly tarih, int? hayvanId, int? haricRandevuId)
    {
        // Üye başkasının hayvan Id'sini verip o hayvanın randevu saatlerini öğrenemesin.
        // "Kendi randevusunu hariç tut" (saat değiştirme) yalnızca admin ekranında kullanılır.
        if (!User.IsInRole("Admin")) haricRandevuId = null;
        if (hayvanId.HasValue && !User.IsInRole("Admin"))
        {
            var hayvan = await _hayvanService.GetByIdForUserAsync(hayvanId.Value, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (hayvan == null) return NotFound();
        }

        var saatler = await _uygunluk.UygunSaatlerAsync(veterinerId, hizmetId, tarih, hayvanId, haricRandevuId);
        return Json(saatler.Select(s => s.ToString("HH:mm")));
    }
}
