using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IHizmetService _hizmetService;
    private readonly IKlinikService _klinikService;

    public HomeController(IVeterinerService veterinerService, IHizmetService hizmetService, IKlinikService klinikService)
    {
        _veterinerService = veterinerService;
        _hizmetService = hizmetService;
        _klinikService = klinikService;
    }

    // Ana sayfa: klinik bilgisi, aktif hizmetler ve hekimler veritabanından gösterilir
    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = (await _klinikService.GetAllAsync()).FirstOrDefault(k => k.Aktif);
        ViewBag.Hizmetler = (await _hizmetService.GetAllAsync()).Where(h => h.Aktif).OrderBy(h => h.Ad).ToList();
        ViewBag.Veterinerler = (await _veterinerService.GetAllAsync()).OrderBy(v => v.Ad).ToList();
        return View();
    }

    public async Task<IActionResult> Hizmetler()
    {
        var hizmetler = (await _hizmetService.GetAllAsync()).Where(h => h.Aktif);
        return View(hizmetler);
    }

    public async Task<IActionResult> Iletisim()
    {
        var klinikler = (await _klinikService.GetAllAsync()).Where(k => k.Aktif);
        return View(klinikler);
    }

    public async Task<IActionResult> Veterinerler()
    {
        var veterinerler = await _veterinerService.GetAllAsync();
        return View(veterinerler);
    }

    // 404 gibi hata kodları için ortak Türkçe sayfa (UseStatusCodePagesWithReExecute)
    [Route("/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        ViewBag.Kod = kod;
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
