using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api;

// API'yi tarayıcı dışından (VetKlinik.http, Swagger) denemek için çerezle oturum açma.
// Sitedeki giriş formuyla aynı Identity çerezini üretir; sonraki istekler bu çerezle yetkilendirilir.
[Route("api/hesap")]
public class HesapController : ApiTemelController
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly UserManager<AppUser> _userManager;

    public HesapController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    /// <summary>E-posta ve şifreyle oturum açar (kimlik çerezi döner).</summary>
    [HttpPost("giris")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<KullaniciDto>> Giris(GirisDto dto)
    {
        var kullanici = await _userManager.FindByEmailAsync(dto.Email);
        if (kullanici == null)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "E-posta veya şifre hatalı.");

        // Sitedeki giriş formuyla aynı ayarlar (hatalı denemeler sayılır, sınırda hesap kilitlenir)
        var sonuc = await _signInManager.PasswordSignInAsync(kullanici, dto.Sifre, isPersistent: false, lockoutOnFailure: true);
        if (sonuc.IsLockedOut)
            return Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Çok fazla hatalı deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin.");
        if (!sonuc.Succeeded)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "E-posta veya şifre hatalı.");

        return await KullaniciBilgisi(kullanici);
    }

    /// <summary>Giriş yapan kullanıcının bilgileri ve rolleri.</summary>
    [HttpGet("ben")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<KullaniciDto>> Ben()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null) return Unauthorized();
        return await KullaniciBilgisi(kullanici);
    }

    /// <summary>Oturumu kapatır.</summary>
    [HttpPost("cikis")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    private async Task<KullaniciDto> KullaniciBilgisi(AppUser k) =>
        new(k.Id, k.Email ?? "", $"{k.Ad} {k.Soyad}".Trim(), (await _userManager.GetRolesAsync(k)).ToList());
}
