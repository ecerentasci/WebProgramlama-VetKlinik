using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/raporlar")]
[Authorize(Roles = "Admin")]
public class RaporlarController : ApiTemelController
{
    private readonly IRaporService _raporService;

    public RaporlarController(IRaporService raporService)
    {
        _raporService = raporService;
    }

    /// <summary>Hizmet türüne göre randevu sayısı ve ciro (yalnızca Admin).</summary>
    /// <remarks>Tarihler isteğe bağlı ve gün olarak dahildir. Ciroya yalnızca Onaylandı ve Tamamlandı randevular girer.</remarks>
    [HttpGet("hizmet-ozet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<HizmetOzetDto>>> HizmetOzet(DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && baslangic > bitis)
        {
            ModelState.AddModelError(nameof(bitis), "Bitiş tarihi başlangıçtan önce olamaz.");
            return ValidationProblem(ModelState);
        }

        return await _raporService.HizmetOzetAsync(baslangic, bitis);
    }
}
