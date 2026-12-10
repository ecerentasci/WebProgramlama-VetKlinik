using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

// Kliniğin haftalık çalışma saatleri. Kurallar burada; controller yalnızca sonucu ekrana taşır.
public class KlinikCalismaSaatiService : IKlinikCalismaSaatiService
{
    private readonly AppDbContext _context;

    public KlinikCalismaSaatiService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<KlinikCalismaSaati>> GetByKlinikIdAsync(int klinikId)
    {
        return await _context.KlinikCalismaSaatleri
            .Where(k => k.KlinikId == klinikId)
            .OrderBy(k => k.Gun)
            .ToListAsync();
    }

    // Kayıt başka bir kliniğe aitse null döner (URL'deki klinikId ile id uyuşmalı)
    public async Task<KlinikCalismaSaati?> GetByIdAsync(int id, int klinikId)
    {
        return await _context.KlinikCalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id && k.KlinikId == klinikId);
    }

    // Ekleme ve düzenleme için aynı kurallar (yeni kayıtta Id = 0)
    public async Task<List<string>> KuralHatalariAsync(KlinikCalismaSaati saat)
    {
        var hatalar = new List<string>();

        // Kapanış saati açılış saatinden sonra olmalı
        if (saat.KapanisSaati <= saat.AciliseSaati)
            hatalar.Add("Kapanış saati açılış saatinden sonra olmalıdır.");

        // Aynı gün için başka bir kayıt olmamalı (düzenlenen kaydın kendisi hariç)
        var ayniGun = await _context.KlinikCalismaSaatleri
            .AnyAsync(k => k.KlinikId == saat.KlinikId && k.Gun == saat.Gun && k.Id != saat.Id);
        if (ayniGun)
            hatalar.Add("Bu gün için zaten çalışma saati tanımlı.");

        return hatalar;
    }

    public async Task CreateAsync(KlinikCalismaSaati saat)
    {
        // Controller dışından çağrılsa da kural atlanamasın
        var hatalar = await KuralHatalariAsync(saat);
        if (hatalar.Count > 0) throw new ArgumentException(hatalar[0]);

        _context.KlinikCalismaSaatleri.Add(saat);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(KlinikCalismaSaati saat)
    {
        var hatalar = await KuralHatalariAsync(saat);
        if (hatalar.Count > 0) throw new ArgumentException(hatalar[0]);

        var mevcut = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.Id == saat.Id && k.KlinikId == saat.KlinikId);
        if (mevcut == null) return false;

        _context.Entry(mevcut).CurrentValues.SetValues(saat);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id, int klinikId)
    {
        var saat = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(k => k.Id == id && k.KlinikId == klinikId);
        if (saat == null) return false;

        _context.KlinikCalismaSaatleri.Remove(saat);
        await _context.SaveChangesAsync();
        return true;
    }
}
