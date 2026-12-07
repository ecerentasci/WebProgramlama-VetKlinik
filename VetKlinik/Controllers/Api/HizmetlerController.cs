using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/hizmetler")]
[AllowAnonymous]
public class HizmetlerController : ApiTemelController
{
    private readonly IHizmetService _hizmetService;

    public HizmetlerController(IHizmetService hizmetService)
    {
        _hizmetService = hizmetService;
    }

    /// <summary>Aktif hizmetler (ad, süre, ücret).</summary>
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele()
    {
        var hizmetler = await _hizmetService.GetAllAsync();
        return hizmetler.Where(h => h.Aktif).OrderBy(h => h.Ad).Select(h => h.ToDto()).ToList();
    }

    /// <summary>Tek hizmet. Yoksa 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _hizmetService.GetByIdAsync(id);
        if (hizmet == null || !hizmet.Aktif) return NotFound();
        return hizmet.ToDto();
    }
}
