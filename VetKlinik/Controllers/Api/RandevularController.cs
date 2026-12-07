using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Randevu API'si. Kurallar (çakışma, müsaitlik, durum geçişleri, yetki) MVC ile aynı RandevuService'te.
// Kimin neyi gördüğü servis sorgusunda belirlenir: üye kendi hayvanlarınınkini, veteriner kendisine
// alınanları, admin hepsini görür. Başkasının randevusu istenirse 404 döner.
[Route("api/randevular")]
[Authorize]
public class RandevularController : ApiTemelController
{
    private readonly IRandevuService _randevuService;

    public RandevularController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    /// <summary>Kullanıcının görebildiği randevular. Durum ve tarih aralığı filtresi isteğe bağlı.</summary>
    /// <remarks>Örnek: GET /api/randevular?durum=Bekliyor&amp;baslangic=2026-12-01&amp;bitis=2026-12-31</remarks>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateTime? baslangic, DateTime? bitis)
    {
        var liste = await _randevuService.FiltreleAsync(new RandevuFiltresi(durum, baslangic, bitis), KullaniciId, AdminMi);
        return liste.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Tek randevu. Başkasınınki ya da olmayan randevu 404 döner.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevuService.GetErisilebilirAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();
        return randevu.ToDto();
    }

    /// <summary>Yeni randevu (Bekliyor durumunda oluşur).</summary>
    /// <remarks>
    /// 201: oluştu (Location başlığında adresi var).
    /// 400: eksik/hatalı alan ya da kural ihlali (geçmiş zaman, hekim çalışmıyor, klinik kapalı...).
    /// 404: hayvan size ait değil ya da hizmet/hekim yok.
    /// 409: hekimin veya hayvanın o saatte başka randevusu var; mesajda en yakın boş saat önerilir.
    /// </remarks>
    [HttpPost]
    [Authorize(Roles = "Uye,Admin")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
    {
        var talep = new RandevuTalebi(dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic!.Value, dto.SahipNotu);

        // Üye yalnızca kendi hayvanına randevu alabilir; admin herkes adına alabilir
        var sonuc = AdminMi
            ? await _randevuService.CreateAsync(talep)
            : await _randevuService.CreateForUserAsync(talep, KullaniciId);
        if (!sonuc.Basarili) return HataSonucu(sonuc);

        var randevu = await _randevuService.GetErisilebilirAsync(sonuc.Veri!.Id, KullaniciId, AdminMi);
        return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, randevu.ToDto());
    }

    /// <summary>Durum değiştir: Onaylandi, Reddedildi (redNedeni zorunlu), Tamamlandi, IptalEdildi.</summary>
    /// <remarks>
    /// Onay / red / tamamlama: randevunun hekimi veya Admin. İptal: hayvanın sahibi veya Admin.
    /// Yetkisi olmayan 404 alır. İzin verilmeyen geçiş (ör. Reddedildi → Onaylandi) 400 döner.
    /// </remarks>
    [HttpPut("{id:int}/durum")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumDto dto)
    {
        var sonuc = dto.Durum switch
        {
            RandevuDurumu.Onaylandi => await _randevuService.OnaylaAsync(id, KullaniciId, AdminMi),
            RandevuDurumu.Reddedildi => await _randevuService.ReddetAsync(id, KullaniciId, AdminMi, dto.RedNedeni),
            RandevuDurumu.Tamamlandi => await _randevuService.TamamlaAsync(id, KullaniciId, AdminMi),
            RandevuDurumu.IptalEdildi => await _randevuService.IptalEtAsync(id, KullaniciId, AdminMi),
            _ => ServiceResult.Gecersiz("Randevu yeniden \"Bekliyor\" durumuna alınamaz.")
        };
        return sonuc.Basarili ? NoContent() : HataSonucu(sonuc);
    }

    /// <summary>Randevuyu siler (yalnızca Admin).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevuService.DeleteAsync(id);
        return sonuc.Basarili ? NoContent() : HataSonucu(sonuc);
    }
}
