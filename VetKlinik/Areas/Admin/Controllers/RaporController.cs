using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Areas.Admin.Controllers;

// Raporlar sayfası yalnızca iskeleti döndürür. Veriler tarayıcıda jQuery ile
// GET /api/raporlar/hizmet-ozet ucundan alınır (wwwroot/js/hizmet-raporu.js).
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RaporController : Controller
{
    public IActionResult Index() => View();
}
