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

    // Detay sayfası için hayvanın aşıları ve muayene notlu randevuları birlikte yüklenir
    private IQueryable<EvcilHayvan> DetayliSorgu() => _context.EvcilHayvanlar
        .Include(h => h.Sahip)
        .Include(h => h.AsiKayitlari)
        .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
        .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
        .Include(h => h.Randevular).ThenInclude(r => r.MuayeneNotu);

    public async Task<List<EvcilHayvan>> GetByUserIdAsync(string userId)
    {
        return await _context.EvcilHayvanlar
            .Where(h => h.SahipId == userId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<EvcilHayvan?> GetByIdForUserAsync(int id, string userId)
    {
        // Başka üyenin hayvanı istenirse null döner → controller 404 verir
        return await DetayliSorgu().FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);
    }

    public async Task<EvcilHayvan?> GetByIdForVeterinerAsync(int id, string veterinerUserId)
    {
        return await DetayliSorgu().FirstOrDefaultAsync(h => h.Id == id
            && h.Randevular.Any(r => r.Veteriner.UserId == veterinerUserId));
    }

    public async Task<List<EvcilHayvan>> GetAllAsync()
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<(List<EvcilHayvan> Liste, int Toplam)> AraAsync(string? arama, int sayfa, int sayfaBoyutu)
    {
        var sorgu = _context.EvcilHayvanlar.Include(h => h.Sahip).AsQueryable();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            sorgu = sorgu.Where(h => h.Ad.Contains(arama) || h.Tur.Contains(arama)
                || (h.Irk != null && h.Irk.Contains(arama)) || h.Sahip.Email!.Contains(arama));
        }

        var toplam = await sorgu.CountAsync();
        var liste = await sorgu
            .OrderBy(h => h.Ad)
            .Skip((sayfa - 1) * sayfaBoyutu)
            .Take(sayfaBoyutu)
            .ToListAsync();

        return (liste, toplam);
    }

    public async Task<EvcilHayvan?> GetByIdAsync(int id)
    {
        return await DetayliSorgu().FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<bool> AyniIsimVarMiAsync(string sahipId, string ad, int haricId = 0)
    {
        if (string.IsNullOrWhiteSpace(ad)) return false; // boş ad zaten [Required] ile reddedilir

        // NOCASE: "pamuk" ile "Pamuk" aynı sayılır (SQLite yalnızca İngilizce harflerde büyük/küçük ayırmaz)
        var temizAd = ad.Trim();
        return await _context.EvcilHayvanlar.AnyAsync(h => h.SahipId == sahipId && h.Id != haricId
            && EF.Functions.Collate(h.Ad, "NOCASE") == temizAd);
    }

    public async Task CreateAsync(EvcilHayvan hayvan)
    {
        hayvan.OlusturulmaTarihi = DateTime.Now;
        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();
    }

    public async Task<ServiceResult> UpdateForUserAsync(EvcilHayvan hayvan, string userId)
    {
        var mevcut = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvan.Id && h.SahipId == userId);
        if (mevcut == null) return ServiceResult.Bulunamadi();

        AlanlariKopyala(mevcut, hayvan);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(EvcilHayvan hayvan)
    {
        var mevcut = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvan.Id);
        if (mevcut == null) return ServiceResult.Bulunamadi();

        AlanlariKopyala(mevcut, hayvan);
        mevcut.SahipId = hayvan.SahipId; // sahibi yalnızca admin değiştirebilir
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // Formdan gelen nesne doğrudan kaydedilmez; sadece düzenlenebilir alanlar aktarılır
    private static void AlanlariKopyala(EvcilHayvan hedef, EvcilHayvan kaynak)
    {
        hedef.Ad = kaynak.Ad;
        hedef.Tur = kaynak.Tur;
        hedef.Irk = kaynak.Irk;
        hedef.DogumTarihi = kaynak.DogumTarihi;
        hedef.Kilo = kaynak.Kilo;
        hedef.Cinsiyet = kaynak.Cinsiyet;
        hedef.FotografYolu = kaynak.FotografYolu;
    }

    public async Task<ServiceResult> DeleteForUserAsync(int id, string userId)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);
        return await SilAsync(hayvan);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id);
        return await SilAsync(hayvan);
    }

    private async Task<ServiceResult> SilAsync(EvcilHayvan? hayvan)
    {
        if (hayvan == null) return ServiceResult.Bulunamadi();

        // Randevu geçmişi silinmesin diye randevusu olan hayvan silinemez (ilişki Restrict)
        if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvan.Id))
            return ServiceResult.Cakisma($"{hayvan.Ad} adlı hayvanın randevu kayıtları olduğu için silinemez.");

        _context.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları cascade ile silinir
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
