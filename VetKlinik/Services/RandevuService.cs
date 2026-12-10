using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class RandevuService : IRandevuService
{
    private readonly AppDbContext _context;
    private readonly IUygunlukService _uygunluk;
    private readonly TimeProvider _zaman;

    public RandevuService(AppDbContext context, IUygunlukService uygunluk, TimeProvider zaman)
    {
        _context = context;
        _uygunluk = uygunluk;
        _zaman = zaman;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    // Listelerde ve detayda gereken ilişkiler birlikte yüklenir
    private IQueryable<Randevu> DetayliSorgu() => _context.Randevular
        .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
        .Include(r => r.Veteriner)
        .Include(r => r.Hizmet)
        .Include(r => r.MuayeneNotu);

    // ---------- Üye ----------

    public async Task<List<Randevu>> GetByUserIdAsync(string userId)
    {
        return await DetayliSorgu()
            .Where(r => r.EvcilHayvan.SahipId == userId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<Randevu?> GetByIdForUserAsync(int id, string userId)
    {
        return await DetayliSorgu().FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan.SahipId == userId);
    }

    public async Task<ServiceResult<Randevu>> CreateForUserAsync(RandevuTalebi talep, string userId)
    {
        // Kural: hayvan randevuyu alan kullanıcıya ait olmalı (formdaki Id değiştirilse bile)
        var hayvanBenim = await _context.EvcilHayvanlar.AnyAsync(h => h.Id == talep.EvcilHayvanId && h.SahipId == userId);
        if (!hayvanBenim) return ServiceResult<Randevu>.Hatali(ServiceResult.Bulunamadi("Evcil hayvan bulunamadı."));

        return await OlusturAsync(talep);
    }

    // ---------- Veteriner ----------

    public async Task<Veteriner?> GetVeterinerByUserIdAsync(string userId)
    {
        return await _context.Veterinerler
            .Include(v => v.Musaitliklar)
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<List<Randevu>> GetByVeterinerUserIdAsync(string userId)
    {
        return await DetayliSorgu()
            .Where(r => r.Veteriner.UserId == userId)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<Randevu?> GetByIdForVeterinerAsync(int id, string userId)
    {
        return await DetayliSorgu().FirstOrDefaultAsync(r => r.Id == id && r.Veteriner.UserId == userId);
    }

    // ---------- Ortak (API / MCP) ----------

    // Görme yetkisi: hayvanın sahibi veya randevunun hekimi (Admin hepsini görür)
    private IQueryable<Randevu> ErisilebilirSorgu(string kullaniciId, bool adminMi)
    {
        var sorgu = DetayliSorgu();
        if (!adminMi)
            sorgu = sorgu.Where(r => r.EvcilHayvan.SahipId == kullaniciId || r.Veteriner.UserId == kullaniciId);
        return sorgu;
    }

    public async Task<List<Randevu>> FiltreleAsync(RandevuFiltresi filtre, string kullaniciId, bool adminMi)
    {
        var sorgu = ErisilebilirSorgu(kullaniciId, adminMi);

        if (filtre.Durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == filtre.Durum.Value);
        if (filtre.Baslangic.HasValue)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= filtre.Baslangic.Value.Date);
        if (filtre.Bitis.HasValue)
            sorgu = sorgu.Where(r => r.BaslangicZamani < filtre.Bitis.Value.Date.AddDays(1)); // bitiş günü dahil

        return await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
    }

    public async Task<Randevu?> GetErisilebilirAsync(int id, string kullaniciId, bool adminMi)
    {
        return await ErisilebilirSorgu(kullaniciId, adminMi).FirstOrDefaultAsync(r => r.Id == id);
    }

    // ---------- Admin ----------

    public async Task<(List<Randevu> Liste, int Toplam)> AraAsync(RandevuDurumu? durum, string? arama, int sayfa, int sayfaBoyutu)
    {
        var sorgu = DetayliSorgu();

        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum.Value);

        if (!string.IsNullOrWhiteSpace(arama))
        {
            sorgu = sorgu.Where(r => r.EvcilHayvan.Ad.Contains(arama)
                || r.EvcilHayvan.Sahip.Email!.Contains(arama)
                || r.Veteriner.Ad.Contains(arama) || r.Veteriner.Soyad.Contains(arama)
                || r.Hizmet.Ad.Contains(arama));
        }

        var toplam = await sorgu.CountAsync();
        var liste = await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .Skip((sayfa - 1) * sayfaBoyutu)
            .Take(sayfaBoyutu)
            .ToListAsync();
        return (liste, toplam);
    }

    public async Task<List<Randevu>> BugunkuRandevularAsync()
    {
        var bugun = Simdi.Date;
        var yarin = bugun.AddDays(1);
        return await DetayliSorgu()
            .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin)
            // iptal edilen ve reddedilen randevular bugünün listesinde gösterilmez
            .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<Randevu?> GetByIdAsync(int id)
    {
        return await DetayliSorgu().FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<ServiceResult<Randevu>> CreateAsync(RandevuTalebi talep)
    {
        if (!await _context.EvcilHayvanlar.AnyAsync(h => h.Id == talep.EvcilHayvanId))
            return ServiceResult<Randevu>.Hatali(ServiceResult.Bulunamadi("Evcil hayvan bulunamadı."));

        return await OlusturAsync(talep);
    }

    public async Task<ServiceResult> ZamanDegistirAsync(int id, int veterinerId, DateTime baslangic)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var randevu = await _context.Randevular.Include(r => r.Hizmet).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return ServiceResult.Bulunamadi();

        if (!RandevuDurumMakinesi.SaatiDolduruyor(randevu.Durum))
            return ServiceResult.Gecersiz($"\"{RandevuDurumMakinesi.Ad(randevu.Durum)}\" durumundaki randevunun zamanı değiştirilemez.");

        // Aynı kurallar; randevunun kendi eski saati çakışma sayılmaz
        var kontrol = await _uygunluk.KontrolEtAsync(veterinerId, randevu.HizmetId, randevu.EvcilHayvanId, baslangic, haricRandevuId: id);
        if (!kontrol.Basarili) return kontrol;

        randevu.VeterinererId = veterinerId;
        randevu.BaslangicZamani = baslangic;
        randevu.BitisZamani = baslangic.AddMinutes(randevu.Hizmet.SureDakika);
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu == null) return ServiceResult.Bulunamadi();

        _context.Randevular.Remove(randevu); // varsa muayene notu da silinir (cascade)
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- Durum değişiklikleri ----------

    public async Task<ServiceResult> OnaylaAsync(int id, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevuAsync(id, kullaniciId, adminMi, hekimIslemi: true);
        if (randevu == null) return ServiceResult.Bulunamadi("Randevu bulunamadı.");

        return await DurumDegistirAsync(randevu, RandevuDurumu.Onaylandi);
    }

    public async Task<ServiceResult> ReddetAsync(int id, string kullaniciId, bool adminMi, string? redNedeni)
    {
        var randevu = await YetkiliRandevuAsync(id, kullaniciId, adminMi, hekimIslemi: true);
        if (randevu == null) return ServiceResult.Bulunamadi("Randevu bulunamadı.");

        redNedeni = redNedeni?.Trim();
        if (string.IsNullOrEmpty(redNedeni))
            return ServiceResult.Gecersiz("Red nedeni yazılmalıdır.");
        if (redNedeni.Length > 500)
            return ServiceResult.Gecersiz("Red nedeni en fazla 500 karakter olabilir.");

        return await DurumDegistirAsync(randevu, RandevuDurumu.Reddedildi, redNedeni);
    }

    public async Task<ServiceResult> TamamlaAsync(int id, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevuAsync(id, kullaniciId, adminMi, hekimIslemi: true);
        if (randevu == null) return ServiceResult.Bulunamadi("Randevu bulunamadı.");

        if (randevu.BaslangicZamani > Simdi)
            return ServiceResult.Gecersiz("Randevu saati gelmeden tamamlandı olarak işaretlenemez.");

        return await DurumDegistirAsync(randevu, RandevuDurumu.Tamamlandi);
    }

    public async Task<ServiceResult> IptalEtAsync(int id, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevuAsync(id, kullaniciId, adminMi, hekimIslemi: false);
        if (randevu == null) return ServiceResult.Bulunamadi("Randevu bulunamadı.");

        // Üye yalnızca gelecekteki randevusunu iptal edebilir; Admin her zaman
        if (!adminMi && randevu.BaslangicZamani <= Simdi)
            return ServiceResult.Gecersiz("Başlama saati geçmiş randevu iptal edilemez.");

        return await DurumDegistirAsync(randevu, RandevuDurumu.IptalEdildi);
    }

    // ---------- Muayene notu ----------

    public async Task<ServiceResult> MuayeneNotuKaydetAsync(int randevuId, MuayeneNotu not, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevuAsync(randevuId, kullaniciId, adminMi, hekimIslemi: true);
        if (randevu == null) return ServiceResult.Bulunamadi("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return ServiceResult.Gecersiz("Muayene notu yalnızca tamamlanmış randevuya yazılabilir.");

        var mevcut = await _context.MuayeneNotlari.FirstOrDefaultAsync(m => m.RandevuId == randevuId);
        if (mevcut == null)
        {
            mevcut = new MuayeneNotu
            {
                RandevuId = randevuId,
                VeterinererId = randevu.VeterinererId,
                OlusturulmaTarihi = Simdi
            };
            _context.MuayeneNotlari.Add(mevcut);
        }

        // Sadece not alanları kopyalanır; randevu ve hekim formdan değiştirilemez
        mevcut.Teshis = not.Teshis;
        mevcut.Bulgular = not.Bulgular;
        mevcut.Tedavi = not.Tedavi;
        mevcut.ReceteVeOneri = not.ReceteVeOneri;
        mevcut.KiloOlcumu = not.KiloOlcumu;

        // Muayenede ölçülen kilo hayvanın güncel kilosu olur
        if (not.KiloOlcumu.HasValue)
            randevu.EvcilHayvan.Kilo = not.KiloOlcumu;

        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- Yardımcılar ----------

    // Kontrol ve kayıt aynı transaction içinde yapılır. SQLite transaction'ı yazma kilidini başta alır;
    // aynı anda gelen ikinci istek bekler, sonra çakışma kontrolünde ilk kaydı görüp reddedilir.
    private async Task<ServiceResult<Randevu>> OlusturAsync(RandevuTalebi talep)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var kontrol = await _uygunluk.KontrolEtAsync(talep.VeterinerId, talep.HizmetId, talep.EvcilHayvanId, talep.Baslangic);
        if (!kontrol.Basarili) return ServiceResult<Randevu>.Hatali(kontrol);

        var hizmet = await _context.Hizmetler.FirstAsync(h => h.Id == talep.HizmetId);
        var randevu = new Randevu
        {
            EvcilHayvanId = talep.EvcilHayvanId,
            VeterinererId = talep.VeterinerId,
            HizmetId = hizmet.Id,
            BaslangicZamani = talep.Baslangic,
            BitisZamani = talep.Baslangic.AddMinutes(hizmet.SureDakika),
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = string.IsNullOrWhiteSpace(talep.SahipNotu) ? null : talep.SahipNotu.Trim(),
            OlusturulmaTarihi = Simdi
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return ServiceResult<Randevu>.Ok(randevu);
    }

    // Randevuyu, işlemi yapan kişinin yetkisi varsa döndürür; yoksa null.
    private async Task<Randevu?> YetkiliRandevuAsync(int id, string kullaniciId, bool adminMi, bool hekimIslemi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return null;
        if (adminMi) return randevu;

        var yetkili = hekimIslemi
            ? randevu.Veteriner.UserId == kullaniciId    // onay/red/tamamla/not: randevunun hekimi
            : randevu.EvcilHayvan.SahipId == kullaniciId; // iptal: hayvanın sahibi
        return yetkili ? randevu : null;
    }

    private async Task<ServiceResult> DurumDegistirAsync(Randevu randevu, RandevuDurumu yeni, string? redNedeni = null)
    {
        if (!RandevuDurumMakinesi.GecisGecerliMi(randevu.Durum, yeni))
        {
            return ServiceResult.Gecersiz(
                $"\"{RandevuDurumMakinesi.Ad(randevu.Durum)}\" durumundaki randevu \"{RandevuDurumMakinesi.Ad(yeni)}\" yapılamaz.");
        }

        randevu.Durum = yeni;
        if (yeni == RandevuDurumu.Reddedildi) randevu.RedNedeni = redNedeni;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
