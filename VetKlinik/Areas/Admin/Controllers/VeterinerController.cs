using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IVeterinerMusaitlikService _musaitlikService;
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public VeterinerController(
        IVeterinerService veterinerService,
        IVeterinerMusaitlikService musaitlikService,
        AppDbContext context,
        UserManager<AppUser> userManager)
    {
        _veterinerService = veterinerService;
        _musaitlikService = musaitlikService;
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var veterinerler = await _veterinerService.GetAllAsync();
        return View(veterinerler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var kayit = await _veterinerService.GetByIdAsync(id);
        if (kayit == null) return NotFound();
        return View(kayit);
    }

    public async Task<IActionResult> Ekle()
    {
        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        ViewBag.Uzmanliklar = await _context.UzmanlikAlanlari.ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Veteriner veteriner, string? Email, string? Sifre, string? Uzmanliklar, string? Hizmetler)
    {
        if (string.IsNullOrEmpty(Email))
        {
            ModelState.AddModelError("Email", "E-posta adresi zorunludur.");
        }

        // Şifre koda yazılmaz; admin yeni hekim hesabı için formda belirler
        if (string.IsNullOrEmpty(Sifre) || Sifre.Length < 3)
        {
            ModelState.AddModelError("Sifre", "Şifre en az 3 karakter olmalıdır.");
        }

        if (ModelState.IsValid && !string.IsNullOrEmpty(Email) && !string.IsNullOrEmpty(Sifre))
        {
            veteriner.Telefon = TelefonBicimi.Bicimle(veteriner.Telefon);

            // Kullanıcı hesabı oluştur
            var user = new AppUser
            {
                UserName = Email,
                Email = Email,
                PhoneNumber = veteriner.Telefon,
                Ad = veteriner.Ad,
                Soyad = veteriner.Soyad
            };

            var result = await _userManager.CreateAsync(user, Sifre);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Veteriner");
                veteriner.UserId = user.Id;

                await _veterinerService.CreateAsync(veteriner);

                // Uzmanlıklar ekle
                if (!string.IsNullOrEmpty(Uzmanliklar))
                {
                    var uzmanlikIds = Uzmanliklar.Split(',').Select(int.Parse);
                    foreach (var uzmanlikId in uzmanlikIds)
                    {
                        _context.VeterinerUzmanliklar.Add(new VeterinerUzmanlik
                        {
                            VeterinererId = veteriner.Id,
                            UzmanlikAlaniId = uzmanlikId
                        });
                    }
                }

                // Hizmetler ekle
                if (!string.IsNullOrEmpty(Hizmetler))
                {
                    var hizmetIds = Hizmetler.Split(',').Select(int.Parse);
                    foreach (var hizmetId in hizmetIds)
                    {
                        _context.VeterinerHizmetler.Add(new VeterinerHizmet
                        {
                            VeterinererId = veteriner.Id,
                            HizmetId = hizmetId
                        });
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Basari"] = $"{veteriner.TamAd} eklendi.";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
        }

        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        ViewBag.Uzmanliklar = await _context.UzmanlikAlanlari.ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
        return View(veteriner);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _veterinerService.GetByIdAsync(id);
        if (veteriner == null) return NotFound();

        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        ViewBag.Uzmanliklar = await _context.UzmanlikAlanlari.ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
        ViewBag.SeciliUzmanliklar = veteriner.Uzmanliklar.Select(u => u.UzmanlikAlaniId).ToList();
        ViewBag.SeciliHizmetler = veteriner.Hizmetler.Select(h => h.HizmetId).ToList();

        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Veteriner veteriner, string? Uzmanliklar, string? Hizmetler)
    {
        if (id != veteriner.Id) return NotFound();

        if (ModelState.IsValid)
        {
            veteriner.Telefon = TelefonBicimi.Bicimle(veteriner.Telefon);
            await _veterinerService.UpdateAsync(veteriner);

            // Uzmanlıkları güncelle
            var existingUzmanliklar = _context.VeterinerUzmanliklar
                .Where(u => u.VeterinererId == id);
            _context.VeterinerUzmanliklar.RemoveRange(existingUzmanliklar);

            if (!string.IsNullOrEmpty(Uzmanliklar))
            {
                var uzmanlikIds = Uzmanliklar.Split(',').Select(int.Parse);
                foreach (var uzmanlikId in uzmanlikIds)
                {
                    _context.VeterinerUzmanliklar.Add(new VeterinerUzmanlik
                    {
                        VeterinererId = id,
                        UzmanlikAlaniId = uzmanlikId
                    });
                }
            }

            // Hizmetleri güncelle
            var existingHizmetler = _context.VeterinerHizmetler
                .Where(h => h.VeterinererId == id);
            _context.VeterinerHizmetler.RemoveRange(existingHizmetler);

            if (!string.IsNullOrEmpty(Hizmetler))
            {
                var hizmetIds = Hizmetler.Split(',').Select(int.Parse);
                foreach (var hizmetId in hizmetIds)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinererId = id,
                        HizmetId = hizmetId
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = $"{veteriner.TamAd} güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Klinikler = await _context.Klinikler.ToListAsync();
        ViewBag.Uzmanliklar = await _context.UzmanlikAlanlari.ToListAsync();
        ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
        return View(veteriner);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _veterinerService.GetByIdAsync(id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var success = await _veterinerService.DeleteAsync(id);
        if (!success)
        {
            ModelState.AddModelError("", "Bu hekimin randevuları var. Silme yapılamadı.");
            var veteriner = await _veterinerService.GetByIdAsync(id);
            if (veteriner == null) return NotFound(); // kayıt hiç yoksa
            return View(veteriner);
        }
        TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Musaitlik(int veterinerId)
    {
        var veteriner = await _veterinerService.GetByIdAsync(veterinerId);
        if (veteriner == null) return NotFound();

        ViewBag.Veteriner = veteriner;
        var musaitliklar = await _musaitlikService.GetByVeterinerIdAsync(veterinerId);
        return View(musaitliklar);
    }

    public async Task<IActionResult> MusaitlikEkle(int veterinerId)
    {
        var veteriner = await _veterinerService.GetByIdAsync(veterinerId);
        if (veteriner == null) return NotFound();

        ViewBag.Veteriner = veteriner;
        ViewBag.VeterinerId = veterinerId;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int veterinerId, VeterinerMusaitlik musaitlik)
    {
        var veteriner = await _veterinerService.GetByIdAsync(veterinerId);
        if (veteriner == null) return NotFound();

        musaitlik.VeterinererId = veterinerId;

        // Önce form doğrulaması (DataAnnotations); geçerse servis kuralları (saat sırası, aynı gün tekrar) uygulanır
        if (ModelState.IsValid)
        {
            try
            {
                await _musaitlikService.CreateAsync(musaitlik);
                TempData["Basari"] = "Müsaitlik eklendi.";
                return RedirectToAction(nameof(Musaitlik), new { veterinerId });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        ViewBag.Veteriner = veteriner;
        ViewBag.VeterinerId = veterinerId;
        return View(musaitlik);
    }

    public async Task<IActionResult> MusaitlikDuzenle(int id, int veterinerId)
    {
        var musaitlik = await _musaitlikService.GetByIdAsync(id);
        if (musaitlik == null || musaitlik.VeterinererId != veterinerId) return NotFound();

        var veteriner = await _veterinerService.GetByIdAsync(veterinerId);
        ViewBag.Veteriner = veteriner;
        ViewBag.VeterinerId = veterinerId;
        return View(musaitlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikDuzenle(int id, int veterinerId, VeterinerMusaitlik musaitlik)
    {
        var existing = await _musaitlikService.GetByIdAsync(id);
        if (existing == null || existing.VeterinererId != veterinerId) return NotFound();

        musaitlik.Id = id;
        musaitlik.VeterinererId = veterinerId;

        if (ModelState.IsValid)
        {
            try
            {
                await _musaitlikService.UpdateAsync(musaitlik);
                TempData["Basari"] = "Müsaitlik güncellendi.";
                return RedirectToAction(nameof(Musaitlik), new { veterinerId });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        var veteriner = await _veterinerService.GetByIdAsync(veterinerId);
        ViewBag.Veteriner = veteriner;
        ViewBag.VeterinerId = veterinerId;
        return View(musaitlik);
    }

    public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
    {
        var musaitlik = await _musaitlikService.GetByIdAsync(id);
        if (musaitlik == null || musaitlik.VeterinererId != veterinerId) return NotFound();

        var veteriner = await _veterinerService.GetByIdAsync(veterinerId);
        ViewBag.Veteriner = veteriner;
        return View(musaitlik);
    }

    [HttpPost, ActionName("MusaitlikSil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSilOnayla(int id, int veterinerId)
    {
        await _musaitlikService.DeleteAsync(id);
        TempData["Basari"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Musaitlik), new { veterinerId });
    }
}
