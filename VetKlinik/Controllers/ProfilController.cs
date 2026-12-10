using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Profilim: kişisel bilgiler ve MCP Erişim Anahtarları.
// Anahtarı yalnızca Üye ve Veteriner üretebilir (MCP araçları onların verisine göre tasarlandı).
[Authorize]
public class ProfilController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IMcpAnahtarService _anahtarService;

    public ProfilController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IMcpAnahtarService anahtarService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _anahtarService = anahtarService;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AnahtarKullanabilir => User.IsInRole("Uye") || User.IsInRole("Veteriner");

    public async Task<IActionResult> Index()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge(); // çerez var ama kullanıcı veritabanında yok

        await AnahtarlariHazirla();
        return View(new ProfilViewModel { Email = kullanici.Email, Ad = kullanici.Ad ?? "", Soyad = kullanici.Soyad ?? "", Telefon = kullanici.Telefon });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfilViewModel model)
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Challenge(); // çerez var ama kullanıcı veritabanında yok

        if (ModelState.IsValid)
        {
            kullanici.Ad = model.Ad.Trim();
            kullanici.Soyad = model.Soyad.Trim();
            kullanici.Telefon = TelefonBicimi.Bicimle(model.Telefon);
            var sonuc = await _userManager.UpdateAsync(kullanici);
            if (sonuc.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(kullanici); // menüdeki ad hemen güncellensin
                TempData["Basari"] = "Bilgileriniz güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            foreach (var hata in sonuc.Errors) ModelState.AddModelError("", hata.Description);
        }

        model.Email = kullanici.Email;
        await AnahtarlariHazirla();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Veteriner")]
    public async Task<IActionResult> AnahtarOlustur(string? anahtarAdi)
    {
        var sonuc = await _anahtarService.OlusturAsync(GetCurrentUserId(), anahtarAdi ?? "");
        if (sonuc.Basarili)
            TempData["YeniAnahtar"] = sonuc.Veri; // yalnızca bir sonraki sayfada bir kez gösterilir
        else
            TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index), null, "mcp");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Veteriner")]
    public async Task<IActionResult> AnahtarIptal(int id)
    {
        var sonuc = await _anahtarService.IptalEtAsync(id, GetCurrentUserId());
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound(); // başkasının anahtarı

        if (sonuc.Basarili) TempData["Basari"] = "Anahtar iptal edildi; bu anahtarla artık MCP'ye bağlanılamaz.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index), null, "mcp");
    }

    private async Task AnahtarlariHazirla()
    {
        ViewBag.AnahtarKullanabilir = AnahtarKullanabilir;
        ViewBag.Anahtarlar = AnahtarKullanabilir ? await _anahtarService.GetByUserIdAsync(GetCurrentUserId()) : [];
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
    }
}
