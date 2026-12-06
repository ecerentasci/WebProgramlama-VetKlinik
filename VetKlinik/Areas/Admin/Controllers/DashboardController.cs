using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly IRandevuService _randevuService;

    public DashboardController(AppDbContext context, UserManager<AppUser> userManager, IRandevuService randevuService)
    {
        _context = context;
        _userManager = userManager;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Index()
    {
        var toplamUye = (await _userManager.GetUsersInRoleAsync("Uye")).Count;
        var toplamHayvan = await _context.EvcilHayvanlar.CountAsync();
        var toplamRandevu = await _context.Randevular.CountAsync();
        var bekleyenRandevu = await _context.Randevular.CountAsync(r => r.Durum == Models.Entities.RandevuDurumu.Bekliyor);

        ViewBag.ToplamUye = toplamUye;
        ViewBag.ToplamHayvan = toplamHayvan;
        ViewBag.ToplamRandevu = toplamRandevu;
        ViewBag.BekleyenRandevu = bekleyenRandevu;
        ViewBag.BugunkuRandevular = await _randevuService.BugunkuRandevularAsync();

        return View();
    }
}
