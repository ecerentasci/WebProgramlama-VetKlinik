using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class UzmanlikAlaniService : IUzmanlikAlaniService
{
    private readonly AppDbContext _context;

    public UzmanlikAlaniService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<UzmanlikAlani>> GetAllAsync()
    {
        return await _context.UzmanlikAlanlari.ToListAsync();
    }

    public async Task<UzmanlikAlani?> GetByIdAsync(int id)
    {
        return await _context.UzmanlikAlanlari.FirstOrDefaultAsync(ua => ua.Id == id);
    }

    public async Task<UzmanlikAlani> CreateAsync(UzmanlikAlani uzmanlikAlani)
    {
        _context.UzmanlikAlanlari.Add(uzmanlikAlani);
        await _context.SaveChangesAsync();
        return uzmanlikAlani;
    }

    public async Task<UzmanlikAlani> UpdateAsync(UzmanlikAlani uzmanlikAlani)
    {
        _context.UzmanlikAlanlari.Update(uzmanlikAlani);
        await _context.SaveChangesAsync();
        return uzmanlikAlani;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var uzmanlikAlani = await _context.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlikAlani == null) return false;

        // Bir hekime atanmış uzmanlık silinmez (bağlantıların sessizce silinmesini önler)
        if (await _context.VeterinerUzmanliklar.AnyAsync(vu => vu.UzmanlikAlaniId == id))
            return false;

        _context.UzmanlikAlanlari.Remove(uzmanlikAlani);
        await _context.SaveChangesAsync();
        return true;
    }
}
