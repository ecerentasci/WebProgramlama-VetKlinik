using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models.Entities;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin bütün randevuları yönetir: filtreleme, ekleme, zaman değiştirme, onay/red/tamamlama/iptal, silme.
// Kurallar üye ve veteriner ekranlarıyla aynı serviste çalışır.
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RandevuController : Controller
{
    private const int SayfaBoyutu = 10;

    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IHizmetService _hizmetService;

    public RandevuController(IRandevuService randevuService, IEvcilHayvanService hayvanService, IHizmetService hizmetService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _hizmetService = hizmetService;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(RandevuDurumu? durum, string? arama, int sayfa = 1)
    {
        if (sayfa < 1) sayfa = 1;
        var (liste, toplam) = await _randevuService.AraAsync(durum, arama, sayfa, SayfaBoyutu);

        ViewBag.Durum = durum;
        ViewBag.Arama = arama;
        ViewBag.Sayfa = sayfa;
        ViewBag.ToplamSayfa = (int)Math.Ceiling(toplam / (double)SayfaBoyutu);
        ViewBag.Toplam = toplam;
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.GetByIdAsync(id);
        if (randevu == null) return NotFound();

        return View(randevu);
    }

    public async Task<IActionResult> Ekle()
    {
        await ListeleriHazirla();
        return View(new RandevuAlViewModel { Tarih = DateTime.Today.AddDays(1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var talep = new RandevuTalebi(model.EvcilHayvanId, model.HizmetId, model.VeterinerId, model.BaslangicHesapla(), model.SahipNotu);
            var sonuc = await _randevuService.CreateAsync(talep);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu oluşturuldu (Bekliyor).";
                return RedirectToAction(nameof(Detay), new { id = sonuc.Veri!.Id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }

        await ListeleriHazirla();
        return View(model);
    }

    // Düzenleme = hekim / tarih / saat değişikliği. Hayvan ve hizmet sabit kalır (ücret kayıttaki gibi).
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await _randevuService.GetByIdAsync(id);
        if (randevu == null) return NotFound();

        ViewBag.Randevu = randevu;
        return View(new RandevuAlViewModel
        {
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinererId,
            Tarih = randevu.BaslangicZamani.Date,
            Saat = randevu.BaslangicZamani.ToString("HH:mm")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuAlViewModel model)
    {
        var randevu = await _randevuService.GetByIdAsync(id);
        if (randevu == null) return NotFound();

        // Hayvan ve hizmet bu ekranda değişmez; formdan gelmeseler de doğrulama hatası sayılmasın
        ModelState.Remove(nameof(RandevuAlViewModel.EvcilHayvanId));
        ModelState.Remove(nameof(RandevuAlViewModel.HizmetId));

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuService.ZamanDegistirAsync(id, model.VeterinerId, model.BaslangicHesapla());
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu zamanı güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }

        ViewBag.Randevu = randevu;
        model.EvcilHayvanId = randevu.EvcilHayvanId;
        model.HizmetId = randevu.HizmetId;
        return View(model);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _randevuService.GetByIdAsync(id);
        if (randevu == null) return NotFound();

        return View(randevu);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var sonuc = await _randevuService.DeleteAsync(id);
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();

        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
        => Yonlendir(await _randevuService.OnaylaAsync(id, GetCurrentUserId(), adminMi: true), id, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? redNedeni)
        => Yonlendir(await _randevuService.ReddetAsync(id, GetCurrentUserId(), adminMi: true, redNedeni), id, "Randevu reddedildi.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id)
        => Yonlendir(await _randevuService.TamamlaAsync(id, GetCurrentUserId(), adminMi: true), id, "Randevu tamamlandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
        => Yonlendir(await _randevuService.IptalEtAsync(id, GetCurrentUserId(), adminMi: true), id, "Randevu iptal edildi.");

    private IActionResult Yonlendir(ServiceResult sonuc, int id, string basariMesaji)
    {
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task ListeleriHazirla()
    {
        var hayvanlar = await _hayvanService.GetAllAsync();
        ViewBag.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem($"{h.Ad} ({h.Tur}) — {h.Sahip.Ad} {h.Sahip.Soyad}", h.Id.ToString()))
            .ToList();

        var hizmetler = await _hizmetService.GetAllAsync();
        ViewBag.Hizmetler = hizmetler.Where(h => h.Aktif)
            .Select(h => new SelectListItem($"{h.Ad} — {h.SureDakika} dk, {h.Ucret:0.##} ₺", h.Id.ToString()))
            .ToList();
    }
}
