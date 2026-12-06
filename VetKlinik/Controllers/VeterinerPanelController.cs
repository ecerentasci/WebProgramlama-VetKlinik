using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Veteriner paneli: kendi randevuları, onay / red / tamamlama, muayene notu, hastanın aşı kayıtları.
// Servis, randevunun bu hekime ait olup olmadığını kontrol eder; başka hekimin randevusu 404 döner.
[Authorize(Roles = "Veteriner")]
public class VeterinerPanelController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IAsiKaydiService _asiService;
    private readonly TimeProvider _zaman;

    public VeterinerPanelController(IRandevuService randevuService, IEvcilHayvanService hayvanService,
        IAsiKaydiService asiService, TimeProvider zaman)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _asiService = asiService;
        _zaman = zaman;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Sekmeler: bekleyen | onayli | bugun | gecmis
    public async Task<IActionResult> Randevular(string sekme = "bekleyen")
    {
        var veteriner = await _randevuService.GetVeterinerByUserIdAsync(GetCurrentUserId());
        if (veteriner == null) return NotFound(); // hesap var ama hekim profili yok

        var tumu = await _randevuService.GetByVeterinerUserIdAsync(GetCurrentUserId());
        var simdi = _zaman.GetLocalNow().DateTime;

        var liste = sekme switch
        {
            "onayli" => tumu.Where(r => r.Durum == RandevuDurumu.Onaylandi),
            "bugun" => tumu.Where(r => r.BaslangicZamani.Date == simdi.Date),
            "gecmis" => tumu.Where(r => r.BaslangicZamani < simdi.Date).OrderByDescending(r => r.BaslangicZamani),
            _ => tumu.Where(r => r.Durum == RandevuDurumu.Bekliyor)
        };

        ViewBag.Sekme = sekme;
        ViewBag.Veteriner = veteriner;
        ViewBag.BekleyenSayisi = tumu.Count(r => r.Durum == RandevuDurumu.Bekliyor);
        return View(liste.ToList());
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.GetByIdForVeterinerAsync(id, GetCurrentUserId());
        if (randevu == null) return NotFound();

        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, GetCurrentUserId(), adminMi: false);
        return SonucaGoreYonlendir(sonuc, id, "Randevu onaylandı.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? redNedeni)
    {
        var sonuc = await _randevuService.ReddetAsync(id, GetCurrentUserId(), adminMi: false, redNedeni);
        return SonucaGoreYonlendir(sonuc, id, "Randevu reddedildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id)
    {
        var sonuc = await _randevuService.TamamlaAsync(id, GetCurrentUserId(), adminMi: false);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Randevu tamamlandı. Şimdi muayene notunu girebilirsiniz.";
            return RedirectToAction(nameof(MuayeneNotu), new { id });
        }
        return SonucaGoreYonlendir(sonuc, id, "");
    }

    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await _randevuService.GetByIdForVeterinerAsync(id, GetCurrentUserId());
        if (randevu == null) return NotFound();
        if (randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu yalnızca tamamlanmış randevuya yazılabilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        ViewBag.Randevu = randevu;
        return View(randevu.MuayeneNotu ?? new MuayeneNotu { KiloOlcumu = randevu.EvcilHayvan.Kilo });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotu not)
    {
        var randevu = await _randevuService.GetByIdForVeterinerAsync(id, GetCurrentUserId());
        if (randevu == null) return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuService.MuayeneNotuKaydetAsync(id, not, GetCurrentUserId(), adminMi: false);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Muayene notu kaydedildi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }

        ViewBag.Randevu = randevu;
        return View(not);
    }

    // Hastanın bilgileri ve aşı geçmişi — yalnızca bu hekime randevu almış hayvanlar
    public async Task<IActionResult> Hayvan(int id)
    {
        var hayvan = await _hayvanService.GetByIdForVeterinerAsync(id, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    public async Task<IActionResult> AsiEkle(int hayvanId)
    {
        var hayvan = await _hayvanService.GetByIdForVeterinerAsync(hayvanId, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(AsiKaydi kaydi)
    {
        var hayvan = await _hayvanService.GetByIdForVeterinerAsync(kaydi.EvcilHayvanId, GetCurrentUserId());
        if (hayvan == null) return NotFound();

        if (ModelState.IsValid)
        {
            var sonuc = await _asiService.CreateForVeterinerAsync(kaydi, GetCurrentUserId());
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();

            TempData["Basari"] = $"{kaydi.AsiAdi} kaydı eklendi.";
            return RedirectToAction(nameof(Hayvan), new { id = kaydi.EvcilHayvanId });
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(kaydi);
    }

    public async Task<IActionResult> Musaitlik()
    {
        var veteriner = await _randevuService.GetVeterinerByUserIdAsync(GetCurrentUserId());
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    private IActionResult SonucaGoreYonlendir(ServiceResult sonuc, int id, string basariMesaji)
    {
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }
}
