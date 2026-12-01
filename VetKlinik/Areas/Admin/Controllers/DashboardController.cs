using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var toplamUye = await _context.Users.CountAsync(u => u.UserName!.Contains("@") && u.Email!.Contains("uye"));
        var toplamHayvan = await _context.EvcilHayvanlar.CountAsync();
        var toplamRandevu = await _context.Randevular.CountAsync();
        var bekleyenRandevu = await _context.Randevular.CountAsync(r => r.Durum == Models.Entities.RandevuDurumu.Bekliyor);

        ViewBag.ToplamUye = toplamUye;
        ViewBag.ToplamHayvan = toplamHayvan;
        ViewBag.ToplamRandevu = toplamRandevu;
        ViewBag.BekleyenRandevu = bekleyenRandevu;

        return View();
    }
}
