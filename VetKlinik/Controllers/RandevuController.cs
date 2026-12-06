using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Üyenin randevuları: randevu alma sihirbazı, Randevularım listesi, detay ve iptal.
// Bütün kurallar ve sahiplik kontrolü RandevuService içinde.
[Authorize(Roles = "Uye")]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IHizmetService _hizmetService;

    public RandevuController(IRandevuService randevuService, IEvcilHayvanService hayvanService, IHizmetService hizmetService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _hizmetService = hizmetService;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Randevularım
    public async Task<IActionResult> Index()
    {
        var randevular = await _randevuService.GetByUserIdAsync(GetCurrentUserId());
        return View(randevular);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.GetByIdForUserAsync(id, GetCurrentUserId());
        if (randevu == null) return NotFound();

        return View(randevu);
    }

    public async Task<IActionResult> Al(int? hayvanId)
    {
        await ListeleriHazirla();
        return View(new RandevuAlViewModel { EvcilHayvanId = hayvanId ?? 0, Tarih = DateTime.Today.AddDays(1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var talep = new RandevuTalebi(model.EvcilHayvanId, model.HizmetId, model.VeterinerId, model.BaslangicHesapla(), model.SahipNotu);
            var sonuc = await _randevuService.CreateForUserAsync(talep, GetCurrentUserId());
            if (sonuc.Tur == HataTuru.Bulunamadi)
                return NotFound(); // başka üyenin hayvanı ya da olmayan hizmet/hekim Id'si gönderilmiş

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Veteriner onayladığında durumu \"Onaylandı\" olacak.";
                return RedirectToAction(nameof(Detay), new { id = sonuc.Veri!.Id });
            }

            // Uygun değilse nedeni (ör. "Dr. Ayşe Kaya 14:00-14:15 arasında başka bir randevuda...") formda gösterilir
            ModelState.AddModelError("", sonuc.Hata!);
        }

        await ListeleriHazirla();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, GetCurrentUserId(), adminMi: false);
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = "Randevu iptal edildi.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task ListeleriHazirla()
    {
        var hayvanlar = await _hayvanService.GetByUserIdAsync(GetCurrentUserId());
        ViewBag.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem($"{h.Ad} ({h.Tur})", h.Id.ToString()))
            .ToList();

        var hizmetler = await _hizmetService.GetAllAsync();
        ViewBag.Hizmetler = hizmetler.Where(h => h.Aktif)
            .Select(h => new SelectListItem($"{h.Ad} — {h.SureDakika} dk, {h.Ucret:0.##} ₺", h.Id.ToString()))
            .ToList();
    }
}
