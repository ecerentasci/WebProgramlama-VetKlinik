using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class KlinikCalismaSaatiController : Controller
{
    private readonly AppDbContext _context;

    public KlinikCalismaSaatiController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int klinikId)
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
        if (klinik == null) return NotFound();

        ViewBag.Klinik = klinik;
        var calismaSlots = await _context.KlinikCalismaSaatleri
            .Where(k => k.KlinikId == klinikId)
            .OrderBy(k => k.Gun)
            .ToListAsync();

        return View(calismaSlots);
    }

    public async Task<IActionResult> Ekle(int klinikId)
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
        if (klinik == null) return NotFound();

        ViewBag.Klinik = klinik;
        ViewBag.KlinikId = klinikId;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int klinikId, KlinikCalismaSaati calismaSlot)
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
        if (klinik == null) return NotFound();

        calismaSlot.KlinikId = klinikId;

        // Kapanış saati açılış saatinden sonra olmalı
        if (calismaSlot.KapanisSaati <= calismaSlot.AciliseSaati)
        {
            ModelState.AddModelError("", "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        // Aynı gün için zaten tanımlı mı
        var existing = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.KlinikId == klinikId && k.Gun == calismaSlot.Gun);
        if (existing != null)
        {
            ModelState.AddModelError("", "Bu gün için zaten çalışma saati tanımlı.");
        }

        if (ModelState.IsValid)
        {
            _context.KlinikCalismaSaatleri.Add(calismaSlot);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Çalışma saati eklendi.";
            return RedirectToAction(nameof(Index), new { klinikId });
        }

        ViewBag.Klinik = klinik;
        ViewBag.KlinikId = klinikId;
        return View(calismaSlot);
    }

    public async Task<IActionResult> Duzenle(int id, int klinikId)
    {
        var calismaSlot = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.Id == id && k.KlinikId == klinikId);
        if (calismaSlot == null) return NotFound();

        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
        ViewBag.Klinik = klinik;
        ViewBag.KlinikId = klinikId;
        return View(calismaSlot);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, int klinikId, KlinikCalismaSaati calismaSlot)
    {
        var existing = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.Id == id && k.KlinikId == klinikId);
        if (existing == null) return NotFound();

        calismaSlot.KlinikId = klinikId;
        calismaSlot.Id = id;

        // Kapanış saati açılış saatinden sonra olmalı
        if (calismaSlot.KapanisSaati <= calismaSlot.AciliseSaati)
        {
            ModelState.AddModelError("", "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (ModelState.IsValid)
        {
            _context.Entry(existing).CurrentValues.SetValues(calismaSlot);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Çalışma saati güncellendi.";
            return RedirectToAction(nameof(Index), new { klinikId });
        }

        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
        ViewBag.Klinik = klinik;
        ViewBag.KlinikId = klinikId;
        return View(calismaSlot);
    }

    public async Task<IActionResult> Sil(int id, int klinikId)
    {
        var calismaSlot = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.Id == id && k.KlinikId == klinikId);
        if (calismaSlot == null) return NotFound();

        var klinik = await _context.Klinikler.FirstOrDefaultAsync(k => k.Id == klinikId);
        ViewBag.Klinik = klinik;
        return View(calismaSlot);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id, int klinikId)
    {
        var calismaSlot = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.Id == id && k.KlinikId == klinikId);
        if (calismaSlot == null) return NotFound();

        _context.KlinikCalismaSaatleri.Remove(calismaSlot);
        await _context.SaveChangesAsync();
        TempData["Basari"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Index), new { klinikId });
    }
}
