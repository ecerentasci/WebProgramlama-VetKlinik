using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin tüm aşı kayıtlarını görür; sonraki dozu yaklaşan/geciken aşılar listenin başında
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class AsiKaydiController : Controller
{
    private readonly IAsiKaydiService _asiService;
    private readonly IEvcilHayvanService _hayvanService;

    public AsiKaydiController(IAsiKaydiService asiService, IEvcilHayvanService hayvanService)
    {
        _asiService = asiService;
        _hayvanService = hayvanService;
    }

    public async Task<IActionResult> Index(string? arama)
    {
        ViewBag.Arama = arama;
        return View(await _asiService.AraAsync(arama));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kayit = await _asiService.GetByIdAsync(id);
        if (kayit == null) return NotFound();
        return View(kayit);
    }

    public async Task<IActionResult> Ekle(int? hayvanId)
    {
        await HayvanListesiHazirla();
        return View(new AsiKaydi { EvcilHayvanId = hayvanId ?? 0, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydi kaydi)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _asiService.CreateAsync(kaydi);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"{kaydi.AsiAdi} kaydı eklendi.";
                return RedirectToAction("Detay", "EvcilHayvan", new { id = kaydi.EvcilHayvanId });
            }
            ModelState.AddModelError(nameof(AsiKaydi.EvcilHayvanId), sonuc.Hata!);
        }

        await HayvanListesiHazirla();
        return View(kaydi);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var kaydi = await _asiService.GetByIdAsync(id);
        if (kaydi == null) return NotFound();

        return View(kaydi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydi kaydi)
    {
        var mevcut = await _asiService.GetByIdAsync(id);
        if (mevcut == null || id != kaydi.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            kaydi.EvcilHayvan = mevcut.EvcilHayvan;
            return View(kaydi);
        }

        await _asiService.UpdateAsync(kaydi);
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var kaydi = await _asiService.GetByIdAsync(id);
        if (kaydi == null) return NotFound();

        return View(kaydi);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var kaydi = await _asiService.GetByIdAsync(id);
        if (kaydi == null) return NotFound();

        await _asiService.DeleteAsync(id);
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kaydi.EvcilHayvanId });
    }

    private async Task HayvanListesiHazirla()
    {
        var hayvanlar = await _hayvanService.GetAllAsync();
        ViewBag.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem($"{h.Ad} ({h.Tur}) — {h.Sahip.Ad} {h.Sahip.Soyad}", h.Id.ToString()))
            .ToList();
    }
}
