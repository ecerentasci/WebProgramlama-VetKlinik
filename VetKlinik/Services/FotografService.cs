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

        // Uzantı ve içerik tipi tarayıcıdan gelir, değiştirilebilir. Dosyanın ilk baytları
        // (imza / "magic number") gerçekten resim olup olmadığını gösterir.
        if (!ResimImzasiVar(dosya))
            return "Dosya içeriği geçerli bir resim değil.";
        return null;
    }

    private static bool ResimImzasiVar(IFormFile dosya)
    {
        var bas = new byte[12];
        using var akis = dosya.OpenReadStream();
        var okunan = akis.Read(bas, 0, bas.Length);
        if (okunan < 12) return false;

        var jpeg = bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF;
        var png = bas[0] == 0x89 && bas[1] == 0x50 && bas[2] == 0x4E && bas[3] == 0x47;
        var webp = bas[0] == (byte)'R' && bas[1] == (byte)'I' && bas[2] == (byte)'F' && bas[3] == (byte)'F'
                && bas[8] == (byte)'W' && bas[9] == (byte)'E' && bas[10] == (byte)'B' && bas[11] == (byte)'P';
        return jpeg || png || webp;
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
