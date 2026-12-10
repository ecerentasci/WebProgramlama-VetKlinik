using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class KlinikCalismaSaatiController : Controller
{
    private readonly IKlinikCalismaSaatiService _calismaSaatiService;
    private readonly IKlinikService _klinikService;

    public KlinikCalismaSaatiController(IKlinikCalismaSaatiService calismaSaatiService, IKlinikService klinikService)
    {
        _calismaSaatiService = calismaSaatiService;
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index(int klinikId)
    {
        var klinik = await _klinikService.GetByIdAsync(klinikId);
        if (klinik == null) return NotFound();

        ViewBag.Klinik = klinik;
        return View(await _calismaSaatiService.GetByKlinikIdAsync(klinikId));
    }

    public async Task<IActionResult> Ekle(int klinikId)
    {
        var klinik = await _klinikService.GetByIdAsync(klinikId);
        if (klinik == null) return NotFound();

        ViewBag.Klinik = klinik;
        ViewBag.KlinikId = klinikId;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int klinikId, KlinikCalismaSaati calismaSlot)
    {
        var klinik = await _klinikService.GetByIdAsync(klinikId);
        if (klinik == null) return NotFound();

        calismaSlot.KlinikId = klinikId;

        // Kural hataları (kapanış > açılış, aynı gün) servisten gelir
        foreach (var hata in await _calismaSaatiService.KuralHatalariAsync(calismaSlot))
            ModelState.AddModelError("", hata);

        if (ModelState.IsValid)
        {
            await _calismaSaatiService.CreateAsync(calismaSlot);
            TempData["Basari"] = "Çalışma saati eklendi.";
            return RedirectToAction(nameof(Index), new { klinikId });
        }

        ViewBag.Klinik = klinik;
        ViewBag.KlinikId = klinikId;
        return View(calismaSlot);
    }

    public async Task<IActionResult> Duzenle(int id, int klinikId)
    {
        var calismaSlot = await _calismaSaatiService.GetByIdAsync(id, klinikId);
        if (calismaSlot == null) return NotFound();

        ViewBag.Klinik = await _klinikService.GetByIdAsync(klinikId);
        ViewBag.KlinikId = klinikId;
        return View(calismaSlot);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, int klinikId, KlinikCalismaSaati calismaSlot)
    {
        var existing = await _calismaSaatiService.GetByIdAsync(id, klinikId);
        if (existing == null) return NotFound();

        calismaSlot.KlinikId = klinikId;
        calismaSlot.Id = id;

        foreach (var hata in await _calismaSaatiService.KuralHatalariAsync(calismaSlot))
            ModelState.AddModelError("", hata);

        if (ModelState.IsValid)
        {
            await _calismaSaatiService.UpdateAsync(calismaSlot);
            TempData["Basari"] = "Çalışma saati güncellendi.";
            return RedirectToAction(nameof(Index), new { klinikId });
        }

        ViewBag.Klinik = await _klinikService.GetByIdAsync(klinikId);
        ViewBag.KlinikId = klinikId;
        return View(calismaSlot);
    }

    public async Task<IActionResult> Sil(int id, int klinikId)
    {
        var calismaSlot = await _calismaSaatiService.GetByIdAsync(id, klinikId);
        if (calismaSlot == null) return NotFound();

        ViewBag.Klinik = await _klinikService.GetByIdAsync(klinikId);
        return View(calismaSlot);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id, int klinikId)
    {
        if (!await _calismaSaatiService.DeleteAsync(id, klinikId)) return NotFound();

        TempData["Basari"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Index), new { klinikId });
    }
}
