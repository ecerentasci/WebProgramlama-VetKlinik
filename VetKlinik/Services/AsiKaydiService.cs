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

    public async Task<List<AsiKaydi>> GetByHayvanIdForUserAsync(int hayvanId, string userId)
    {
        return await _context.AsiKayitlari
            .Where(a => a.EvcilHayvanId == hayvanId && a.EvcilHayvan.SahipId == userId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();
    }

    public async Task<AsiKaydi?> GetByIdForUserAsync(int id, string userId)
    {
        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.SahipId == userId);
    }

    public async Task<ServiceResult> CreateForUserAsync(AsiKaydi kaydi, string userId)
    {
        // Formdaki hayvan Id'si değiştirilse bile başkasının hayvanına aşı eklenemez
        var hayvanBenim = await _context.EvcilHayvanlar.AnyAsync(h => h.Id == kaydi.EvcilHayvanId && h.SahipId == userId);
        if (!hayvanBenim) return ServiceResult.Bulunamadi("Evcil hayvan bulunamadı.");

        return await EkleAsync(kaydi);
    }

    public async Task<ServiceResult> UpdateForUserAsync(AsiKaydi kaydi, string userId)
    {
        var mevcut = await _context.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == kaydi.Id && a.EvcilHayvan.SahipId == userId);
        if (mevcut == null) return ServiceResult.Bulunamadi();

        AlanlariKopyala(mevcut, kaydi); // üye aşının hangi hayvana ait olduğunu değiştiremez
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteForUserAsync(int id, string userId)
    {
        var kaydi = await _context.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.SahipId == userId);
        if (kaydi == null) return ServiceResult.Bulunamadi();

        _context.AsiKayitlari.Remove(kaydi);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CreateForVeterinerAsync(AsiKaydi kaydi, string veterinerUserId)
    {
        var hastasi = await _context.Randevular
            .AnyAsync(r => r.EvcilHayvanId == kaydi.EvcilHayvanId && r.Veteriner.UserId == veterinerUserId);
        if (!hastasi) return ServiceResult.Bulunamadi("Evcil hayvan bulunamadı.");

        return await EkleAsync(kaydi);
    }

    public async Task<List<AsiKaydi>> AraAsync(string? arama)
    {
        var sorgu = _context.AsiKayitlari
            .Include(a => a.EvcilHayvan).ThenInclude(h => h.Sahip)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            sorgu = sorgu.Where(a => a.AsiAdi.Contains(arama) || a.EvcilHayvan.Ad.Contains(arama));
        }

        // Sonraki dozu en yakın olanlar üstte; dozu olmayanlar en sonda
        return await sorgu
            .OrderBy(a => a.SonrakiDozTarihi == null)
            .ThenBy(a => a.SonrakiDozTarihi)
            .ToListAsync();
    }

    public async Task<AsiKaydi?> GetByIdAsync(int id)
    {
        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan).ThenInclude(h => h.Sahip)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<ServiceResult> CreateAsync(AsiKaydi kaydi)
    {
        if (!await _context.EvcilHayvanlar.AnyAsync(h => h.Id == kaydi.EvcilHayvanId))
            return ServiceResult.Bulunamadi("Evcil hayvan bulunamadı.");

        return await EkleAsync(kaydi);
    }

    public async Task<ServiceResult> UpdateAsync(AsiKaydi kaydi)
    {
        var mevcut = await _context.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == kaydi.Id);
        if (mevcut == null) return ServiceResult.Bulunamadi();

        AlanlariKopyala(mevcut, kaydi);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var kaydi = await _context.AsiKayitlari.FindAsync(id);
        if (kaydi == null) return ServiceResult.Bulunamadi();

        _context.AsiKayitlari.Remove(kaydi);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> EkleAsync(AsiKaydi kaydi)
    {
        kaydi.OlusturulmaTarihi = DateTime.Now;
        _context.AsiKayitlari.Add(kaydi);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static void AlanlariKopyala(AsiKaydi hedef, AsiKaydi kaynak)
    {
        hedef.AsiAdi = kaynak.AsiAdi;
        hedef.YapildigiTarih = kaynak.YapildigiTarih;
        hedef.SonrakiDozTarihi = kaynak.SonrakiDozTarihi;
        hedef.Not = kaynak.Not;
    }
}
