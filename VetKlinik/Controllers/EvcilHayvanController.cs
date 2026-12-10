using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Üyenin kendi evcil hayvanları. Her sorgu oturumdaki kullanıcının Id'siyle filtrelenir.
[Authorize(Roles = "Uye")]
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IFotografService _fotografService;

    public EvcilHayvanController(IEvcilHayvanService hayvanService, IFotografService fotografService)
    {
        _hayvanService = hayvanService;
        _fotografService = fotografService;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _hayvanService.GetByUserIdAsync(GetCurrentUserId());
        return View(hayvanlar);
    }

    public IActionResult Ekle()
    {
        return View(new EvcilHayvan { DogumTarihi = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvan hayvan, IFormFile? fotograf)
    {
        // Sahip formdan değil, oturumdaki kullanıcıdan alınır
        hayvan.SahipId = GetCurrentUserId();

        var fotografHatasi = _fotografService.Dogrula(fotograf);
        if (fotografHatasi != null) ModelState.AddModelError("", fotografHatasi);
        if (await _hayvanService.AyniIsimVarMiAsync(hayvan.SahipId, hayvan.Ad))
            ModelState.AddModelError(nameof(hayvan.Ad), "Bu isimde bir hayvan zaten kayıtlı. Ayırt etmek için farklı bir ad girin.");
        if (!ModelState.IsValid) return View(hayvan);

        if (fotograf != null && fotograf.Length > 0)
            hayvan.FotografYolu = await _fotografService.KaydetAsync(fotograf);

        await _hayvanService.CreateAsync(hayvan);
        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan, IFormFile? fotograf)
    {
        var userId = GetCurrentUserId();
        var mevcut = await _hayvanService.GetByIdForUserAsync(id, userId);
        if (mevcut == null || id != hayvan.Id) return NotFound();

        var fotografHatasi = _fotografService.Dogrula(fotograf);
        if (fotografHatasi != null) ModelState.AddModelError("", fotografHatasi);
        if (await _hayvanService.AyniIsimVarMiAsync(userId, hayvan.Ad, id))
            ModelState.AddModelError(nameof(hayvan.Ad), "Bu isimde bir hayvan zaten kayıtlı. Ayırt etmek için farklı bir ad girin.");
        if (!ModelState.IsValid) return View(hayvan);

        var eskiFotograf = mevcut.FotografYolu;
        hayvan.FotografYolu = eskiFotograf;
        if (fotograf != null && fotograf.Length > 0)
            hayvan.FotografYolu = await _fotografService.KaydetAsync(fotograf);

        var sonuc = await _hayvanService.UpdateForUserAsync(hayvan, userId);
        if (!sonuc.Basarili) return NotFound();

        if (hayvan.FotografYolu != eskiFotograf) _fotografService.Sil(eskiFotograf);
        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var userId = GetCurrentUserId();
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, userId);
        if (hayvan == null) return NotFound();

        var sonuc = await _hayvanService.DeleteForUserAsync(id, userId);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            return View(hayvan);
        }

        _fotografService.Sil(hayvan.FotografYolu);
        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
