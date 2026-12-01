using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class KlinikController : Controller
{
    private readonly IKlinikService _service;

    public KlinikController(IKlinikService service)
    {
        _service = service;
    }

    public async Task<IActionResult> Index()
    {
        var klinikler = await _service.GetAllAsync();
        return View(klinikler);
    }

    public IActionResult Ekle()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Klinik klinik)
    {
        if (ModelState.IsValid)
        {
            await _service.CreateAsync(klinik);
            return RedirectToAction(nameof(Index));
        }
        return View(klinik);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _service.GetByIdAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Klinik klinik)
    {
        if (id != klinik.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _service.UpdateAsync(klinik);
            return RedirectToAction(nameof(Index));
        }
        return View(klinik);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var klinik = await _service.GetByIdAsync(id);
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var success = await _service.DeleteAsync(id);
        if (!success)
        {
            ModelState.AddModelError("", "Kliniğe bağlı hizmetler var. Silme yapılamadı.");
            var klinik = await _service.GetByIdAsync(id);
            return View(klinik);
        }
        return RedirectToAction(nameof(Index));
    }
}
