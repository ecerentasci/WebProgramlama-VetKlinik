using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class VeterinerMusaitlikService : IVeterinerMusaitlikService
{
    private readonly AppDbContext _context;

    public VeterinerMusaitlikService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<VeterinerMusaitlik>> GetByVeterinerIdAsync(int veterinerId)
    {
        return await _context.VeterinerMusaitliklar
            .Where(m => m.VeterinererId == veterinerId)
            .OrderBy(m => m.Gun)
            .ToListAsync();
    }

    public async Task<VeterinerMusaitlik?> GetByIdAsync(int id)
    {
        // AsNoTracking: düzenlemede controller yeni bir nesneyle UpdateAsync çağırır;
        // burada izlenen bir kopya kalırsa EF aynı Id için ikinci nesneyi kabul etmez.
        return await _context.VeterinerMusaitliklar
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task CreateAsync(VeterinerMusaitlik musaitlik)
    {
        // Bitiş saati başlangıçtan sonra olmalı
        if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
        {
            throw new ArgumentException("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        // Aynı gün için zaten tanımlı mı
        var existing = await _context.VeterinerMusaitliklar
            .FirstOrDefaultAsync(m => m.VeterinererId == musaitlik.VeterinererId && m.Gun == musaitlik.Gun);
        if (existing != null)
        {
            throw new ArgumentException("Bu gün için zaten müsaitlik tanımlı.");
        }

        // Kliniğin çalışma saatleri denetlenir (Faz 7'de randevu oluşturma sırasında)
        _context.VeterinerMusaitliklar.Add(musaitlik);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(VeterinerMusaitlik musaitlik)
    {
        // Bitiş saati başlangıçtan sonra olmalı
        if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
        {
            throw new ArgumentException("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        // Gün değiştirilirse, o gün için hekimin başka bir kaydı olmamalı (kendisi hariç)
        var ayniGun = await _context.VeterinerMusaitliklar.AnyAsync(m => m.VeterinererId == musaitlik.VeterinererId
            && m.Gun == musaitlik.Gun && m.Id != musaitlik.Id);
        if (ayniGun)
        {
            throw new ArgumentException("Bu gün için zaten müsaitlik tanımlı.");
        }

        _context.VeterinerMusaitliklar.Update(musaitlik);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var musaitlik = await _context.VeterinerMusaitliklar
            .FirstOrDefaultAsync(m => m.Id == id);

        if (musaitlik == null) return false;

        _context.VeterinerMusaitliklar.Remove(musaitlik);
        await _context.SaveChangesAsync();
        return true;
    }
}
