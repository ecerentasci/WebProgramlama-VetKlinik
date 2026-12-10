using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (ModelState.IsValid)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user != null)
            {
                // lockoutOnFailure: hatalı şifreler sayılır, sınır aşılınca hesap geçici kilitlenir (Program.cs)
                var result = await _signInManager.PasswordSignInAsync(user, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    // Açık yönlendirme (open redirect) koruması: yalnızca site içi adreslere dönülür
                    if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
                    return RedirectToAction("Index", "Home");
                }
                if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin.");
                    return View(model);
                }
            }

            ModelState.AddModelError(string.Empty, "Geçersiz giriş denemesi.");
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (ModelState.IsValid)
        {
            model.Email = model.Email.Trim().ToLowerInvariant();
            model.Telefon = TelefonBicimi.Bicimle(model.Telefon)!;

            var user = new AppUser
            {
                UserName = model.Email,
                Email = model.Email,
                Ad = model.Ad,
                Soyad = model.Soyad,
                Telefon = model.Telefon,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Sifre);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Uye");
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        return View(model);
    }

    // Rolü yetmeyen kullanıcı buraya yönlendirilir (403)
    [HttpGet]
    public IActionResult ErisimReddedildi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
