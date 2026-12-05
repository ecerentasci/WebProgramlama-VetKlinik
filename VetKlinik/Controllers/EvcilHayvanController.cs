using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Uye")]
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IAsiKaydiService _asiService;
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;
    private const long MaxFileSize = 2 * 1024 * 1024; // 2 MB

    public EvcilHayvanController(
        IEvcilHayvanService hayvanService,
        IAsiKaydiService asiService,
        AppDbContext context,
        IWebHostEnvironment env)
    {
        _hayvanService = hayvanService;
        _asiService = asiService;
        _context = context;
        _env = env;
    }

    private string GetCurrentUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
    }

    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var hayvanlar = await _hayvanService.GetByUserIdAsync(userId);
        return View(hayvanlar);
    }

    public IActionResult Ekle()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvan hayvan, IFormFile? fotograf)
    {
        var userId = GetCurrentUserId();
        hayvan.SahipId = userId;

        if (ModelState.IsValid)
        {
            if (fotograf != null && fotograf.Length > 0)
            {
                if (fotograf.Length > MaxFileSize)
                {
                    ModelState.AddModelError("", "Fotoğraf 2 MB'dan büyük olamaz.");
                }
                else if (!IsValidImageFile(fotograf))
                {
                    ModelState.AddModelError("", "Lütfen geçerli bir resim dosyası seçiniz (jpg, png, webp).");
                }
                else if (ModelState.IsValid)
                {
                    hayvan.FotografYolu = await SaveUploadedFile(fotograf);
                }
            }

            if (ModelState.IsValid)
            {
                await _hayvanService.CreateAsync(hayvan);
                return RedirectToAction(nameof(Index));
            }
        }

        return View(hayvan);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var userId = GetCurrentUserId();
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, userId);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var userId = GetCurrentUserId();
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, userId);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan, IFormFile? fotograf)
    {
        var userId = GetCurrentUserId();
        var existing = await _hayvanService.GetByIdForUserAsync(id, userId);
        if (existing == null) return NotFound();

        if (id != hayvan.Id) return NotFound();

        hayvan.SahipId = userId;
        hayvan.FotografYolu = existing.FotografYolu;

        if (ModelState.IsValid)
        {
            if (fotograf != null && fotograf.Length > 0)
            {
                if (fotograf.Length > MaxFileSize)
                {
                    ModelState.AddModelError("", "Fotoğraf 2 MB'dan büyük olamaz.");
                }
                else if (!IsValidImageFile(fotograf))
                {
                    ModelState.AddModelError("", "Lütfen geçerli bir resim dosyası seçiniz (jpg, png, webp).");
                }
                else if (ModelState.IsValid)
                {
                    // Eski fotoğrafı sil
                    if (!string.IsNullOrEmpty(existing.FotografYolu))
                    {
                        DeleteUploadedFile(existing.FotografYolu);
                    }
                    hayvan.FotografYolu = await SaveUploadedFile(fotograf);
                }
            }

            if (ModelState.IsValid)
            {
                await _hayvanService.UpdateAsync(hayvan);
                return RedirectToAction(nameof(Index));
            }
        }

        return View(hayvan);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var userId = GetCurrentUserId();
        var hayvan = await _hayvanService.GetByIdForUserAsync(id, userId);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var userId = GetCurrentUserId();
        var success = await _hayvanService.DeleteForUserAsync(id, userId);
        if (!success) return NotFound();

        return RedirectToAction(nameof(Index));
    }

    private bool IsValidImageFile(IFormFile file)
    {
        var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var validMimeTypes = new[] { "image/jpeg", "image/png", "image/webp" };

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var mime = file.ContentType.ToLowerInvariant();

        return validExtensions.Contains(ext) && validMimeTypes.Contains(mime);
    }

    private async Task<string> SaveUploadedFile(IFormFile file)
    {
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(uploadsDir, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return $"/uploads/hayvanlar/{fileName}";
    }

    private void DeleteUploadedFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return;
        var fullPath = Path.Combine(_env.WebRootPath, filePath.TrimStart('/'));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
