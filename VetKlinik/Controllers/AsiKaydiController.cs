using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Üyenin kendi hayvanlarının aşı kayıtları. Sahiplik kontrolü serviste yapılır.
[Authorize(Roles = "Uye")]
public class AsiKaydiController : Controller
{
    private readonly IAsiKaydiService _asiService;
    private readonly IEvcilHayvanService _hayvanService;

    public AsiKaydiController(IAsiKaydiService asiService, IEvcilHayvanService hayvanService)
    {
        _asiService = asiService;
        _hayvanService = hayvanService;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await _hayvanService.GetByIdForUserAsync(hayvanId, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydi kaydi)
    {
        var userId = GetCurrentUserId();
        if (ModelState.IsValid)
        {
            var sonuc = await _asiService.CreateForUserAsync(kaydi, userId);
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();

            TempData["Basari"] = $"{kaydi.AsiAdi} kaydı eklendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = kaydi.EvcilHayvanId });
        }

        var hayvan = await _hayvanService.GetByIdForUserAsync(kaydi.EvcilHayvanId, userId);
        if (hayvan == null) return NotFound();
        ViewBag.HayvanAdi = hayvan.Ad;
        return View(kaydi);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var kaydi = await _asiService.GetByIdForUserAsync(id, GetCurrentUserId());
        if (kaydi == null) return NotFound();

        ViewBag.HayvanAdi = kaydi.EvcilHayvan.Ad;
        return View(kaydi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydi kaydi)
    {
        var userId = GetCurrentUserId();
        var mevcut = await _asiService.GetByIdForUserAsync(id, userId);
        if (mevcut == null || id != kaydi.Id) return NotFound();

        if (ModelState.IsValid)
        {
            await _asiService.UpdateForUserAsync(kaydi, userId);
            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
        }

        ViewBag.HayvanAdi = mevcut.EvcilHayvan.Ad;
        kaydi.EvcilHayvanId = mevcut.EvcilHayvanId;
        return View(kaydi);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var kaydi = await _asiService.GetByIdForUserAsync(id, GetCurrentUserId());
        if (kaydi == null) return NotFound();

        return View(kaydi);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var userId = GetCurrentUserId();
        var kaydi = await _asiService.GetByIdForUserAsync(id, userId);
        if (kaydi == null) return NotFound();

        await _asiService.DeleteForUserAsync(id, userId);
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kaydi.EvcilHayvanId });
    }
}
