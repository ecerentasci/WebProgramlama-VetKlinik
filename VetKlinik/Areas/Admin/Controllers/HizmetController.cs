using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly IHizmetService _hizmetService;
    private readonly AppDbContext _context;

    public HizmetController(IHizmetService hizmetService, AppDbContext context)
    {
        _hizmetService = hizmetService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _hizmetService.GetAllAsync();
        return View(hizmetler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kayit = await _hizmetService.GetDetayAsync(id);
        if (kayit == null) return NotFound();
        return View(kayit);
    }

    public async Task<IActionResult> Ekle()
    {
        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Hizmet hizmet)
    {
        if (ModelState.IsValid)
        {
            await _hizmetService.CreateAsync(hizmet);
            TempData["Basari"] = $"{hizmet.Ad} hizmeti eklendi.";
            return RedirectToAction(nameof(Index));
        }
        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        return View(hizmet);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _hizmetService.GetByIdAsync(id);
        if (hizmet == null) return NotFound();
        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _hizmetService.UpdateAsync(hizmet);
            TempData["Basari"] = $"{hizmet.Ad} hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        return View(hizmet);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _hizmetService.GetByIdAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var success = await _hizmetService.DeleteAsync(id);
        if (!success)
        {
            ModelState.AddModelError("", "Bu hizmete bağlı randevular var. Silme yapılamadı.");
            var hizmet = await _hizmetService.GetByIdAsync(id);
            if (hizmet == null) return NotFound(); // kayıt hiç yoksa
            return View(hizmet);
        }
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
