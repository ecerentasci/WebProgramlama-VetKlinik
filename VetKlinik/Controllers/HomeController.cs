using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly IVeterinerService _veterinerService;

    public HomeController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> Veterinerler()
    {
        var veterinerler = await _veterinerService.GetAllAsync();
        return View(veterinerler);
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
