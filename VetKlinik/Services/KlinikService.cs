using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class KlinikService : IKlinikService
{
    private readonly AppDbContext _context;

    public KlinikService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Klinik>> GetAllAsync()
    {
        return await _context.Klinikler
            .Include(k => k.CalismaSaatleri)
            .ToListAsync();
    }

    public async Task<Klinik?> GetByIdAsync(int id)
    {
        return await _context.Klinikler
            .Include(k => k.CalismaSaatleri)
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
    }

    public async Task<Klinik> CreateAsync(Klinik klinik)
    {
        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();
        return klinik;
    }

    public async Task<Klinik> UpdateAsync(Klinik klinik)
    {
        _context.Klinikler.Update(klinik);
        await _context.SaveChangesAsync();
        return klinik;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var klinik = await _context.Klinikler.FindAsync(id);
        if (klinik == null) return false;

        // Kliniğe bağlı hizmetler varsa silme
        var hizmetSayisi = await _context.Hizmetler.CountAsync(h => h.KlinikId == id);
        if (hizmetSayisi > 0) return false;

        _context.Klinikler.Remove(klinik);
        await _context.SaveChangesAsync();
        return true;
    }
}
