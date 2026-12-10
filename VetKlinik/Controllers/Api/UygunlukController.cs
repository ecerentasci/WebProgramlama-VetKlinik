using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Randevu sihirbazı hekim + tarih seçilince boş saatleri buradan jQuery AJAX ile alır.
// Saatler UygunlukService'ten gelir; randevu kaydedilirken aynı kurallar sunucuda tekrar kontrol edilir.
[Route("api/uygunluk")]
[AllowAnonymous]
public class UygunlukController : ApiTemelController
{
    private readonly IUygunlukService _uygunluk;
    private readonly IEvcilHayvanService _hayvanService;

    public UygunlukController(IUygunlukService uygunluk, IEvcilHayvanService hayvanService)
    {
        _uygunluk = uygunluk;
        _hayvanService = hayvanService;
    }

    /// <summary>Verilen gün ve hizmet için boş saati olan hekimler ve boş saatleri (15 dk adımlarla).</summary>
    /// <param name="hizmetId">Hizmet</param>
    /// <param name="tarih">Gün (yyyy-MM-dd)</param>
    /// <param name="veterinerId">İsteğe bağlı: yalnızca bu hekim</param>
    /// <param name="evcilHayvanId">İsteğe bağlı: hayvanın kendi randevularıyla çakışan saatler de çıkarılır (sahibi olmalısınız)</param>
    /// <param name="haricRandevuId">Yalnızca Admin: saati değiştirilen randevu dolu sayılmaz</param>
    /// <param name="doluSaatler">İsteğe bağlı: true ise dolu saatler de "doluSaatler" alanında, çakışma nedeniyle döner (randevu sihirbazı)</param>
    /// <remarks>Gün kapalıysa ya da hiç boş saat yoksa boş liste döner. doluSaatler verilmezse cevap eskisiyle aynıdır.</remarks>
    [HttpGet]
    [HttpGet("/api/veterinerler/uygun")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunHekimDto>>> Getir(
        [FromQuery, BindRequired] int hizmetId,
        [FromQuery, BindRequired] DateOnly tarih,
        int? veterinerId, int? evcilHayvanId, int? haricRandevuId, bool doluSaatler = false)
    {
        if (!AdminMi)
        {
            haricRandevuId = null;
            // Başkasının hayvan Id'si verilip o hayvanın randevu saatleri öğrenilemesin
            if (evcilHayvanId.HasValue && await _hayvanService.GetByIdForUserAsync(evcilHayvanId.Value, KullaniciId) == null)
                return NotFound();
        }

        var liste = await _uygunluk.UygunHekimlerAsync(hizmetId, tarih, veterinerId, evcilHayvanId, haricRandevuId, doluSaatler);
        return liste.Select(u => u.ToDto()).ToList();
    }
}
