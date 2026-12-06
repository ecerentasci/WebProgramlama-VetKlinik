namespace VetKlinik.Services;

public interface IFotografService
{
    string? Dogrula(IFormFile? dosya);
    Task<string> KaydetAsync(IFormFile dosya);
    void Sil(string? yol);
}

// Evcil hayvan fotoğraflarının yükleme kuralları tek yerde
public class FotografService : IFotografService
{
    private const long MaxBoyut = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] IzinliTipler = ["image/jpeg", "image/png", "image/webp"];

    private readonly IWebHostEnvironment _env;

    public FotografService(IWebHostEnvironment env)
    {
        _env = env;
    }

    // Hata yoksa null döner. Uzantı + içerik tipi + boyut birlikte kontrol edilir.
    public string? Dogrula(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return null;

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (dosya.Length > MaxBoyut)
            return "Fotoğraf 2 MB'dan büyük olamaz.";
        if (!IzinliUzantilar.Contains(uzanti) || !IzinliTipler.Contains(dosya.ContentType.ToLowerInvariant()))
            return "Lütfen geçerli bir resim dosyası seçiniz (jpg, png, webp).";
        return null;
    }

    // Dosya adı GUID ile yeniden verilir; kullanıcının verdiği dosya adı sunucuda kullanılmaz
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = $"{Guid.NewGuid()}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        using (var stream = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
        {
            await dosya.CopyToAsync(stream);
        }

        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tamYol = Path.Combine(_env.WebRootPath, yol.TrimStart('/'));
        if (File.Exists(tamYol)) File.Delete(tamYol);
    }
}
