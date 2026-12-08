using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class McpAnahtarService : IMcpAnahtarService
{
    public const string AnahtarOneki = "vk_";
    public const int KullaniciBasinaEnFazla = 5;

    private readonly AppDbContext _context;
    private readonly TimeProvider _zaman;

    public McpAnahtarService(AppDbContext context, TimeProvider zaman)
    {
        _context = context;
        _zaman = zaman;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    // Anahtar 32 baytlık rastgele değer olduğu için tahmin edilemez; bu yüzden tuzsuz SHA-256 yeterlidir
    // (parolalar gibi yavaş hash gerekmez). Veritabanı sızsa bile hash'ten anahtar geri elde edilemez.
    public static string HashHesapla(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar))).ToLowerInvariant();

    public async Task<List<McpErisimAnahtari>> GetByUserIdAsync(string userId)
    {
        return await _context.McpErisimAnahtarlari
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.OlusturulmaTarihi)
            .ToListAsync();
    }

    public async Task<ServiceResult<string>> OlusturAsync(string userId, string ad)
    {
        ad = ad.Trim();
        if (ad.Length is 0 or > 50)
            return ServiceResult<string>.Hatali(ServiceResult.Gecersiz("Anahtar adı 1-50 karakter olmalıdır."));

        var aktifSayisi = await _context.McpErisimAnahtarlari.CountAsync(a => a.UserId == userId && !a.IptalEdildi);
        if (aktifSayisi >= KullaniciBasinaEnFazla)
            return ServiceResult<string>.Hatali(ServiceResult.Gecersiz(
                $"En fazla {KullaniciBasinaEnFazla} aktif anahtarınız olabilir. Kullanmadığınız bir anahtarı iptal edin."));

        // Kriptografik rastgele üreteç; URL ve başlıkta sorun çıkarmayan Base64Url biçimi
        var anahtar = AnahtarOneki + Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        _context.McpErisimAnahtarlari.Add(new McpErisimAnahtari
        {
            UserId = userId,
            Ad = ad,
            Hash = HashHesapla(anahtar),
            Onek = anahtar[..7],
            OlusturulmaTarihi = Simdi
        });
        await _context.SaveChangesAsync();

        return ServiceResult<string>.Ok(anahtar);
    }

    public async Task<ServiceResult> IptalEtAsync(int id, string userId)
    {
        var kayit = await _context.McpErisimAnahtarlari.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
        if (kayit == null) return ServiceResult.Bulunamadi("Anahtar bulunamadı.");
        if (kayit.IptalEdildi) return ServiceResult.Gecersiz("Anahtar zaten iptal edilmiş.");

        kayit.IptalEdildi = true;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<McpErisimAnahtari?> DogrulaAsync(string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar) || !anahtar.StartsWith(AnahtarOneki)) return null;

        var hash = HashHesapla(anahtar);
        var kayit = await _context.McpErisimAnahtarlari
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Hash == hash && !a.IptalEdildi);
        if (kayit == null) return null;

        kayit.SonKullanilmaTarihi = Simdi;
        await _context.SaveChangesAsync();
        return kayit;
    }

    private static string Base64UrlEncode(byte[] veri) =>
        Convert.ToBase64String(veri).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
