using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/evcilhayvanlar")]
[Authorize]
public class EvcilHayvanlarController : ApiTemelController
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly TimeProvider _zaman;

    public EvcilHayvanlarController(IEvcilHayvanService hayvanService, TimeProvider zaman)
    {
        _hayvanService = hayvanService;
        _zaman = zaman;
    }

    /// <summary>Giriş yapan üyenin evcil hayvanları.</summary>
    [HttpGet]
    [Authorize(Roles = "Uye")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
    {
        var hayvanlar = await _hayvanService.GetByUserIdAsync(KullaniciId);
        return hayvanlar.Select(h => h.ToDto()).ToList();
    }

    /// <summary>Hayvanın aşı geçmişi ve yaklaşan (30 gün içinde / gecikmiş) aşıları.</summary>
    /// <remarks>Sahibi, hayvana randevusu olan veteriner veya Admin görebilir. Diğerleri 404 alır.</remarks>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiOzetiDto>> Asilar(int id)
    {
        // Sahiplik kontrolü servis sorgusunun içinde (IDOR koruması)
        EvcilHayvan? hayvan;
        if (AdminMi) hayvan = await _hayvanService.GetByIdAsync(id);
        else if (User.IsInRole("Veteriner")) hayvan = await _hayvanService.GetByIdForVeterinerAsync(id, KullaniciId);
        else hayvan = await _hayvanService.GetByIdForUserAsync(id, KullaniciId);

        if (hayvan == null) return NotFound();
        return hayvan.AsiOzeti(_zaman.GetLocalNow().Date);
    }
}
