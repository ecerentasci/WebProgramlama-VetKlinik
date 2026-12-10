using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Data;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin tüm üyelerin hayvanlarını görür ve yönetir
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class EvcilHayvanController : Controller
{
    private const int SayfaBoyutu = 10;

    private readonly IEvcilHayvanService _hayvanService;
    private readonly IFotografService _fotografService;
    private readonly UserManager<AppUser> _userManager;

    public EvcilHayvanController(IEvcilHayvanService hayvanService, IFotografService fotografService, UserManager<AppUser> userManager)
    {
        _hayvanService = hayvanService;
        _fotografService = fotografService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? arama, int sayfa = 1)
    {
        if (sayfa < 1) sayfa = 1;
        var (liste, toplam) = await _hayvanService.AraAsync(arama, sayfa, SayfaBoyutu);

        ViewBag.Arama = arama;
        ViewBag.Sayfa = sayfa;
        ViewBag.ToplamSayfa = (int)Math.Ceiling(toplam / (double)SayfaBoyutu);
        ViewBag.Toplam = toplam;
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _hayvanService.GetByIdAsync(id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    public async Task<IActionResult> Ekle()
    {
        await SahipListesiHazirla();
        return View(new EvcilHayvan { DogumTarihi = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvan hayvan)
    {
        await SahipKontrol(hayvan.SahipId);
        if (await _hayvanService.AyniIsimVarMiAsync(hayvan.SahipId, hayvan.Ad))
            ModelState.AddModelError(nameof(hayvan.Ad), "Bu isimde bir hayvan zaten kayıtlı. Ayırt etmek için farklı bir ad girin.");
        if (!ModelState.IsValid)
        {
            await SahipListesiHazirla();
            return View(hayvan);
        }

        await _hayvanService.CreateAsync(hayvan);
        TempData["Basari"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _hayvanService.GetByIdAsync(id);
        if (hayvan == null) return NotFound();

        await SahipListesiHazirla();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan)
    {
        var mevcut = await _hayvanService.GetByIdAsync(id);
        if (mevcut == null || id != hayvan.Id) return NotFound();

        await SahipKontrol(hayvan.SahipId);
        if (await _hayvanService.AyniIsimVarMiAsync(hayvan.SahipId, hayvan.Ad, id))
            ModelState.AddModelError(nameof(hayvan.Ad), "Bu isimde bir hayvan zaten kayıtlı. Ayırt etmek için farklı bir ad girin.");
        if (!ModelState.IsValid)
        {
            await SahipListesiHazirla();
            return View(hayvan);
        }

        hayvan.FotografYolu = mevcut.FotografYolu; // admin fotoğrafı değiştirmez
        await _hayvanService.UpdateAsync(hayvan);
        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _hayvanService.GetByIdAsync(id);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var hayvan = await _hayvanService.GetByIdAsync(id);
        if (hayvan == null) return NotFound();

        var sonuc = await _hayvanService.DeleteAsync(id);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            return View(hayvan);
        }

        _fotografService.Sil(hayvan.FotografYolu);
        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Hayvan yalnızca "Uye" rolündeki bir kullanıcıya atanabilir
    private async Task SahipKontrol(string? sahipId)
    {
        var sahip = string.IsNullOrEmpty(sahipId) ? null : await _userManager.FindByIdAsync(sahipId);
        if (sahip == null || !await _userManager.IsInRoleAsync(sahip, "Uye"))
            ModelState.AddModelError(nameof(EvcilHayvan.SahipId), "Lütfen geçerli bir üye seçiniz.");
    }

    private async Task SahipListesiHazirla()
    {
        var uyeler = await _userManager.GetUsersInRoleAsync("Uye");
        ViewBag.Sahipler = uyeler
            .OrderBy(u => u.Ad)
            .Select(u => new SelectListItem($"{u.Ad} {u.Soyad} ({u.Email})", u.Id))
            .ToList();
    }
}
