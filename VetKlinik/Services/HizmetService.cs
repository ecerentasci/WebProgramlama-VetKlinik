using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class HizmetService : IHizmetService
{
    private readonly AppDbContext _context;

    public HizmetService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Hizmet>> GetAllAsync()
    {
        return await _context.Hizmetler.ToListAsync();
    }

    public async Task<Hizmet?> GetByIdAsync(int id)
    {
        return await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<Hizmet?> GetDetayAsync(int id)
    {
        return await _context.Hizmetler
            .Include(h => h.Klinik)
            .Include(h => h.VeterinerHizmetler).ThenInclude(vh => vh.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<Hizmet> CreateAsync(Hizmet hizmet)
    {
        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
        return hizmet;
    }

    public async Task<Hizmet> UpdateAsync(Hizmet hizmet)
    {
        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();
        return hizmet;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null) return false;

        // Hizmete bağlı randevular varsa silme
        var randevuSayisi = await _context.Randevular.CountAsync(r => r.HizmetId == id);
        if (randevuSayisi > 0) return false;

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();
        return true;
    }
}
