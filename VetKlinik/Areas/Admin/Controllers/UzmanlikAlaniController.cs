using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UzmanlikAlaniController : Controller
{
    private readonly IUzmanlikAlaniService _service;

    public UzmanlikAlaniController(IUzmanlikAlaniService service)
    {
        _service = service;
    }

    public async Task<IActionResult> Index()
    {
        var uzmanlikAlanlari = await _service.GetAllAsync();
        return View(uzmanlikAlanlari);
    }

    public IActionResult Ekle()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(UzmanlikAlani uzmanlikAlani)
    {
        if (ModelState.IsValid)
        {
            await _service.CreateAsync(uzmanlikAlani);
            TempData["Basari"] = $"{uzmanlikAlani.Ad} eklendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(uzmanlikAlani);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var uzmanlikAlani = await _service.GetByIdAsync(id);
        if (uzmanlikAlani == null) return NotFound();
        return View(uzmanlikAlani);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, UzmanlikAlani uzmanlikAlani)
    {
        if (id != uzmanlikAlani.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _service.UpdateAsync(uzmanlikAlani);
            TempData["Basari"] = $"{uzmanlikAlani.Ad} güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(uzmanlikAlani);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var uzmanlikAlani = await _service.GetByIdAsync(id);
        if (uzmanlikAlani == null) return NotFound();
        return View(uzmanlikAlani);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var success = await _service.DeleteAsync(id);
        if (!success)
        {
            ModelState.AddModelError("", "Bu uzmanlık alanı bir veya daha fazla hekime atanmış. Önce hekimlerden kaldırın.");
            var uzmanlikAlani = await _service.GetByIdAsync(id);
            if (uzmanlikAlani == null) return NotFound(); // kayıt hiç yoksa
            return View(uzmanlikAlani);
        }
        TempData["Basari"] = "Uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
