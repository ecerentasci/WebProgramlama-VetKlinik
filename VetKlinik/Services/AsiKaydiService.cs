using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class AsiKaydiService : IAsiKaydiService
{
    private readonly AppDbContext _context;

    public AsiKaydiService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<AsiKaydi>> GetByHayvanIdAsync(int hayvanId)
    {
        return await _context.AsiKayitlari
            .Where(a => a.EvcilHayvanId == hayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();
    }

    public async Task<IEnumerable<AsiKaydi>> GetByHayvanIdForUserAsync(int hayvanId, string userId)
    {
        return await _context.AsiKayitlari
            .Where(a => a.EvcilHayvan.Id == hayvanId && a.EvcilHayvan.SahipId == userId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();
    }

    public async Task<AsiKaydi?> GetByIdAsync(int id)
    {
        return await _context.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<AsiKaydi?> GetByIdForUserAsync(int id, string userId)
    {
        return await _context.AsiKayitlari
            .Where(a => a.Id == id && a.EvcilHayvan.SahipId == userId)
            .FirstOrDefaultAsync();
    }

    public async Task CreateAsync(AsiKaydi kaydi)
    {
        kaydi.OlusturulmaTarihi = DateTime.Now;
        _context.AsiKayitlari.Add(kaydi);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(AsiKaydi kaydi)
    {
        _context.AsiKayitlari.Update(kaydi);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var kaydi = await _context.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == id);
        if (kaydi == null) return false;

        _context.AsiKayitlari.Remove(kaydi);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteForUserAsync(int id, string userId)
    {
        var kaydi = await _context.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.SahipId == userId);
        if (kaydi == null) return false;

        _context.AsiKayitlari.Remove(kaydi);
        await _context.SaveChangesAsync();
        return true;
    }
}
