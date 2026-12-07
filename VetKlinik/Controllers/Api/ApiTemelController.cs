using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// API controller'larının ortak yardımcıları.
// Servisten gelen hata türü burada HTTP koduna çevrilir; gövde ProblemDetails (RFC 7807) olur.
[ApiController]
[Produces("application/json")]
public abstract class ApiTemelController : ControllerBase
{
    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    protected bool AdminMi => User.IsInRole("Admin");

    protected ActionResult HataSonucu(ServiceResult sonuc) => sonuc.Tur switch
    {
        HataTuru.Bulunamadi => Problem(statusCode: StatusCodes.Status404NotFound, title: "Bulunamadı", detail: sonuc.Hata),
        HataTuru.Cakisma => Problem(statusCode: StatusCodes.Status409Conflict, title: "Randevu uygun değil", detail: sonuc.Hata),
        _ => Problem(statusCode: StatusCodes.Status400BadRequest, title: "İşlem yapılamadı", detail: sonuc.Hata)
    };
}
