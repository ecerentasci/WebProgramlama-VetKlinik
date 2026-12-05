using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class EvcilHayvanService : IEvcilHayvanService
{
    private readonly AppDbContext _context;

    public EvcilHayvanService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<EvcilHayvan>> GetAllAsync()
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .ToListAsync();
    }

    public async Task<IEnumerable<EvcilHayvan>> GetByUserIdAsync(string userId)
    {
        return await _context.EvcilHayvanlar
            .Where(h => h.SahipId == userId)
            .Include(h => h.AsiKayitlari)
            .ToListAsync();
    }

    public async Task<EvcilHayvan?> GetByIdAsync(int id)
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<EvcilHayvan?> GetByIdForUserAsync(int id, string userId)
    {
        return await _context.EvcilHayvanlar
            .Where(h => h.Id == id && h.SahipId == userId)
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync();
    }

    public async Task CreateAsync(EvcilHayvan hayvan)
    {
        hayvan.OlusturulmaTarihi = DateTime.Now;
        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(EvcilHayvan hayvan)
    {
        _context.EvcilHayvanlar.Update(hayvan);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return false;

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteForUserAsync(int id, string userId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);
        if (hayvan == null) return false;

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return true;
    }
}
