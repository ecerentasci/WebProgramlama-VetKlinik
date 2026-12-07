using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class VeterinerService : IVeterinerService
{
    private readonly AppDbContext _context;

    public VeterinerService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Veteriner>> GetAllAsync()
    {
        return await _context.Veterinerler
            .Include(v => v.User)
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(u => u.UzmanlikAlani)
            .Include(v => v.Hizmetler).ThenInclude(h => h.Hizmet)
            .ToListAsync();
    }

    public async Task<IEnumerable<Veteriner>> GetByKlinikIdAsync(int klinikId)
    {
        return await _context.Veterinerler
            .Where(v => v.KlinikId == klinikId)
            .Include(v => v.User)
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(u => u.UzmanlikAlani)
            .Include(v => v.Hizmetler).ThenInclude(h => h.Hizmet)
            .ToListAsync();
    }

    public async Task<List<Veteriner>> AraAsync(string? uzmanlik, int? hizmetId, int? klinikId)
    {
        var sorgu = _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(u => u.UzmanlikAlani)
            .Include(v => v.Hizmetler).ThenInclude(h => h.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.UzmanlikAlani.Ad.Contains(uzmanlik)));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId.Value));
        if (klinikId.HasValue)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);

        return await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
    }

    public async Task<List<Veteriner>> GetByHizmetIdAsync(int hizmetId)
    {
        return await _context.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId))
            .OrderBy(v => v.Ad)
            .ToListAsync();
    }

    public async Task<Veteriner?> GetByIdAsync(int id)
    {
        return await _context.Veterinerler
            .Include(v => v.User)
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(u => u.UzmanlikAlani)
            .Include(v => v.Hizmetler).ThenInclude(h => h.Hizmet)
            .Include(v => v.Musaitliklar)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task CreateAsync(Veteriner veteriner)
    {
        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Veteriner veteriner)
    {
        _context.Veterinerler.Update(veteriner);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Randevular)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null) return false;

        // Randevusu varsa silme
        if (veteriner.Randevular.Any())
        {
            return false;
        }

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();
        return true;
    }
}
