using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/veterinerler")]
[AllowAnonymous]
public class VeterinerlerController : ApiTemelController
{
    private readonly IVeterinerService _veterinerService;

    public VeterinerlerController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    /// <summary>Hekimler. Filtreler isteğe bağlı: uzmanlık adı (içerir), hizmet, klinik.</summary>
    /// <remarks>Örnek: GET /api/veterinerler?hizmetId=1 — o hizmeti verebilen hekimler (randevu sihirbazı kullanır).</remarks>
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId, int? klinikId)
    {
        var liste = await _veterinerService.AraAsync(uzmanlik, hizmetId, klinikId);
        return liste.Select(v => v.ToDto()).ToList();
    }

    /// <summary>Tek hekim. Yoksa 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _veterinerService.GetByIdAsync(id);
        if (veteriner == null) return NotFound();
        return veteriner.ToDto();
    }
}
