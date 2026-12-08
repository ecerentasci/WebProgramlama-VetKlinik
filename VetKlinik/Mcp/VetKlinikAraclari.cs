using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using ModelContextProtocol.Server;
using VetKlinik.Dtos;
using VetKlinik.Models.Entities;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// MCP araçları. Asistan (Claude Desktop, VS Code, MCP Inspector) bu metotları çağırır.
// - Kullanıcı, McpToken şemasıyla doğrulanan isteğin kimliğinden (IHttpContextAccessor) alınır.
// - Bütün iş kuralları MVC ve API ile aynı servislerde; burada yalnızca girdi çevirme ve okunaklı metin üretme var.
// - Servis sorguları sahibine göre filtrelediği için başkasının hayvanı/randevusu "bulunamadı" olarak görünür.
[McpServerToolType]
public class VetKlinikAraclari
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private const int YaklasanGun = Services.AsiTakvimi.YaklasanGunSayisi; // metot adıyla karışmasın
    private static readonly string[] TarihSaatBicimleri = ["yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss"];

    private readonly IHttpContextAccessor _httpContext;
    private readonly IHizmetService _hizmetService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IUygunlukService _uygunluk;
    private readonly IRandevuService _randevuService;
    private readonly TimeProvider _zaman;

    public VetKlinikAraclari(IHttpContextAccessor httpContext, IHizmetService hizmetService, IEvcilHayvanService hayvanService,
        IUygunlukService uygunluk, IRandevuService randevuService, TimeProvider zaman)
    {
        _httpContext = httpContext;
        _hizmetService = hizmetService;
        _hayvanService = hayvanService;
        _uygunluk = uygunluk;
        _randevuService = randevuService;
        _zaman = zaman;
    }

    private ClaimsPrincipal Kullanici => _httpContext.HttpContext!.User;
    private string KullaniciId => Kullanici.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => Kullanici.IsInRole("Admin");
    private DateTime Bugun => _zaman.GetLocalNow().Date;

    // ---------------- Okuyan araçlar ----------------

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikteki aktif hizmetleri listeler: hizmetId, ad, süre (dakika) ve ücret (TL). " +
                 "Uygun saat sormadan veya randevu almadan önce doğru hizmetId'yi bulmak için kullanın.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = (await _hizmetService.GetAllAsync()).Where(h => h.Aktif).OrderBy(h => h.Id).ToList();
        if (hizmetler.Count == 0) return "Klinikte aktif hizmet yok.";

        var sb = new StringBuilder("Aktif hizmetler:\n");
        foreach (var h in hizmetler)
            sb.AppendLine($"- hizmetId={h.Id}: {h.Ad} — {h.SureDakika} dk, {Para(h.Ucret)}");
        return sb.ToString();
    }

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler (ad, Id, tür, ırk, yaş, kilo).")]
    public async Task<string> Hayvanlarim()
    {
        var hayvanlar = await _hayvanService.GetByUserIdAsync(KullaniciId);
        if (hayvanlar.Count == 0) return "Kayıtlı evcil hayvanınız yok. Hayvan eklemek için siteden \"Hayvanlarım\" sayfasını kullanın.";

        var sb = new StringBuilder("Evcil hayvanlarınız:\n");
        foreach (var h in hayvanlar)
        {
            var yas = Bugun.Year - h.DogumTarihi.Year - (Bugun.DayOfYear < h.DogumTarihi.DayOfYear ? 1 : 0);
            var kilo = h.Kilo.HasValue ? $", {h.Kilo.Value.ToString("0.#", Tr)} kg" : "";
            sb.AppendLine($"- {h.Ad} (Id {h.Id}): {h.Tur}{(h.Irk != null ? ", " + h.Irk : "")}, {yas} yaşında{kilo}");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Verilen gün ve hizmet için boş saati olan veterinerleri ve boş başlangıç saatlerini (15 dakikalık adımlarla) listeler. " +
                 "Çalışma saatleri, hekim müsaitliği, hizmet süresi ve mevcut randevularla çakışma hesaba katılır.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet Id'si (hizmetleri_listele ile öğrenilir)")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-15)")] string tarih,
        [Description("İsteğe bağlı: yalnızca bu veterinerin saatleri")] int? veterinerId = null)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return $"Tarih anlaşılamadı: \"{tarih}\". yyyy-MM-dd biçiminde yazın (ör. 2026-12-15).";

        var hizmet = await _hizmetService.GetByIdAsync(hizmetId);
        if (hizmet == null || !hizmet.Aktif) return $"hizmetId={hizmetId} bulunamadı. Geçerli Id'ler için hizmetleri_listele aracını kullanın.";

        var liste = await _uygunluk.UygunHekimlerAsync(hizmetId, gun, veterinerId);
        var baslik = $"{gun.ToString("dd.MM.yyyy dddd", Tr)} — {hizmet.Ad} ({hizmet.SureDakika} dk)";
        if (liste.Count == 0)
            return $"{baslik}: uygun saat yok (klinik kapalı, hekim çalışmıyor, gün geçmişte ya da bütün saatler dolu). Başka bir gün deneyin.";

        var sb = new StringBuilder($"{baslik} için boş saatler:\n");
        foreach (var u in liste)
            sb.AppendLine($"- {u.TamAd} (veterinerId={u.VeterinerId}): {string.Join(", ", u.Saatler.Select(s => s.ToString("HH:mm")))}");
        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının aşı geçmişini ve sıradaki / yaklaşan / gecikmiş aşılarını gösterir. " +
                 "\"Pamuk'un bir sonraki aşısı ne zaman?\" gibi soruları cevaplamak için kullanın.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk) ya da Id'si")] string hayvanAdi)
    {
        var (hayvan, hata) = await HayvanBulAsync(hayvanAdi);
        if (hayvan == null) return hata!;

        var ozet = hayvan.AsiOzeti(Bugun);
        if (ozet.Gecmis.Count == 0) return $"{hayvan.Ad} için kayıtlı aşı yok.";

        var sb = new StringBuilder($"{hayvan.Ad} ({hayvan.Tur}) aşı takvimi — bugün {Bugun:dd.MM.yyyy}\n");

        var siradaki = ozet.Gecmis
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= Bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .FirstOrDefault();
        sb.AppendLine(siradaki != null
            ? $"Sıradaki aşı: {siradaki.AsiAdi} — {siradaki.SonrakiDozTarihi:dd.MM.yyyy} ({(siradaki.SonrakiDozTarihi!.Value.Date - Bugun).Days} gün sonra)"
            : "Planlanmış bir sonraki doz yok.");

        var geciken = ozet.Yaklasanlar.Where(a => a.Durum == nameof(AsiDurumu.Gecikmis)).ToList();
        foreach (var a in geciken)
            sb.AppendLine($"GECİKMİŞ: {a.AsiAdi} — {a.SonrakiDozTarihi:dd.MM.yyyy} tarihinde yapılmalıydı ({(Bugun - a.SonrakiDozTarihi!.Value.Date).Days} gün geçti)");

        var yaklasan = ozet.Yaklasanlar.Where(a => a.Durum == nameof(AsiDurumu.Yaklasiyor)).ToList();
        if (yaklasan.Count > 0)
            sb.AppendLine($"{YaklasanGun} gün içinde yapılacaklar: " +
                          string.Join(", ", yaklasan.Select(a => $"{a.AsiAdi} ({a.SonrakiDozTarihi:dd.MM.yyyy})")));

        sb.AppendLine("Geçmiş aşılar:");
        foreach (var a in ozet.Gecmis)
            sb.AppendLine($"- {a.YapildigiTarih:dd.MM.yyyy}: {a.AsiAdi}" +
                          (a.SonrakiDozTarihi.HasValue ? $" (sonraki doz {a.SonrakiDozTarihi:dd.MM.yyyy})" : ""));
        return sb.ToString();
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının randevularını listeler (üye: kendi hayvanlarının, veteriner: kendisine alınan randevular). " +
                 "İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, IptalEdildi, Tamamlandi.")]
    public async Task<string> Randevularim(
        [Description("İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, IptalEdildi veya Tamamlandi")] string? durum = null)
    {
        RandevuDurumu? filtre = null;
        if (!string.IsNullOrWhiteSpace(durum))
        {
            filtre = DurumCoz(durum);
            if (filtre == null)
                return $"Durum anlaşılamadı: \"{durum}\". Geçerli değerler: {string.Join(", ", Enum.GetNames<RandevuDurumu>())}.";
        }

        var liste = await _randevuService.FiltreleAsync(new RandevuFiltresi(filtre), KullaniciId, AdminMi);
        if (liste.Count == 0) return filtre == null ? "Randevunuz yok." : $"\"{RandevuDurumMakinesi.Ad(filtre.Value)}\" durumunda randevunuz yok.";

        var sb = new StringBuilder($"Randevularınız ({liste.Count}):\n");
        foreach (var r in liste)
            sb.AppendLine(RandevuSatiri(r));
        return sb.ToString();
    }

    // ---------------- Veri yazan araçlar ----------------

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Description("Kullanıcının evcil hayvanı için \"Bekliyor\" durumunda yeni randevu oluşturur (veteriner sonra onaylar). " +
                 "Saat uygun değilse nedenini açıklar ve aynı gün için alternatif boş saatler önerir. " +
                 "Önce hizmetleri_listele ve uygun_saatler ile hizmetId, veterinerId ve boş saati bulun.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Pamuk) ya da Id'si")] string hayvanAdi,
        [Description("Hizmet Id'si")] int hizmetId,
        [Description("Veteriner Id'si")] int veterinerId,
        [Description("Başlangıç zamanı, yyyy-MM-ddTHH:mm biçiminde (ör. 2026-12-15T10:30)")] string tarihSaat,
        [Description("İsteğe bağlı: şikâyet veya not")] string? not = null)
    {
        if (!DateTime.TryParseExact(tarihSaat, TarihSaatBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return $"Tarih/saat anlaşılamadı: \"{tarihSaat}\". yyyy-MM-ddTHH:mm biçiminde yazın (ör. 2026-12-15T10:30).";
        if (not?.Length > 500) return "Not en fazla 500 karakter olabilir.";

        var (hayvan, hata) = await HayvanBulAsync(hayvanAdi);
        if (hayvan == null) return hata!;

        // Kurallar (sahiplik, müsaitlik, çakışma, geçmiş zaman) MVC ve API ile aynı serviste
        var sonuc = await _randevuService.CreateForUserAsync(
            new RandevuTalebi(hayvan.Id, hizmetId, veterinerId, baslangic, not), KullaniciId);

        if (sonuc.Basarili)
        {
            var r = await _randevuService.GetErisilebilirAsync(sonuc.Veri!.Id, KullaniciId, AdminMi);
            return "Randevu oluşturuldu. Veteriner onayladığında durumu \"Onaylandı\" olacak.\n" + RandevuSatiri(r!);
        }

        var cevap = new StringBuilder($"Randevu oluşturulamadı: {sonuc.Hata}\n");
        if (sonuc.Tur != HataTuru.Bulunamadi)
        {
            // Aynı gün için alternatifler (hayvanın kendi randevularıyla çakışan saatler de çıkarılır)
            var alternatifler = await _uygunluk.UygunHekimlerAsync(hizmetId, DateOnly.FromDateTime(baslangic), evcilHayvanId: hayvan.Id);
            if (alternatifler.Count == 0)
            {
                cevap.AppendLine("Bu gün için başka boş saat yok; başka bir gün deneyin (uygun_saatler aracı).");
            }
            else
            {
                cevap.AppendLine($"{baslangic:dd.MM.yyyy} için alternatif boş saatler:");
                foreach (var a in alternatifler.OrderByDescending(a => a.VeterinerId == veterinerId))
                    cevap.AppendLine($"- {a.TamAd} (veterinerId={a.VeterinerId}): {string.Join(", ", a.Saatler.Take(8).Select(s => s.ToString("HH:mm")))}" +
                                     (a.Saatler.Count > 8 ? $" ... (toplam {a.Saatler.Count})" : ""));
            }
        }
        return cevap.ToString();
    }

    [McpServerTool(Name = "randevu_iptal", ReadOnly = false, Destructive = true)]
    [Description("Kullanıcının kendi randevusunu iptal eder (yalnızca Bekliyor veya Onaylandı durumundaki, saati geçmemiş randevular). " +
                 "randevuId randevularim aracından öğrenilir.")]
    public async Task<string> RandevuIptal(
        [Description("İptal edilecek randevunun Id'si")] int randevuId)
    {
        var sonuc = await _randevuService.IptalEtAsync(randevuId, KullaniciId, AdminMi);
        if (sonuc.Basarili) return $"#{randevuId} numaralı randevu iptal edildi.";
        if (sonuc.Tur == HataTuru.Bulunamadi) return $"#{randevuId} numaralı randevunuz bulunamadı.";
        return $"Randevu iptal edilemedi: {sonuc.Hata}";
    }

    // ---------------- Yardımcılar ----------------

    // Hayvanı ada (büyük/küçük harf duyarsız, Türkçe) ya da Id'ye göre bulur.
    // Yalnızca kullanıcının kendi hayvanları arasında arar: başkasının hayvanı "bulunamadı" olur.
    private async Task<(EvcilHayvan? Hayvan, string? Hata)> HayvanBulAsync(string hayvanAdi)
    {
        var hayvanlar = await _hayvanService.GetByUserIdAsync(KullaniciId);
        if (hayvanlar.Count == 0) return (null, "Kayıtlı evcil hayvanınız yok.");

        var aranan = hayvanAdi.Trim();
        var eslesenler = int.TryParse(aranan, out var id)
            ? hayvanlar.Where(h => h.Id == id).ToList()
            : hayvanlar.Where(h => string.Compare(h.Ad, aranan, Tr, CompareOptions.IgnoreCase) == 0).ToList();

        if (eslesenler.Count == 0)
            return (null, $"\"{aranan}\" adında bir evcil hayvanınız bulunamadı. Kayıtlı hayvanlarınız: " +
                          string.Join(", ", hayvanlar.Select(h => $"{h.Ad} (Id {h.Id})")) + ".");
        if (eslesenler.Count > 1)
            return (null, $"\"{aranan}\" adında birden fazla hayvanınız var; Id ile belirtin: " +
                          string.Join(", ", eslesenler.Select(h => $"{h.Ad} (Id {h.Id}, {h.Tur})")) + ".");

        // Aşı kayıtlarıyla birlikte yükle (sahiplik filtresi serviste)
        var detay = await _hayvanService.GetByIdForUserAsync(eslesenler[0].Id, KullaniciId);
        return (detay, null);
    }

    // "Onaylandi", "onaylandı", "Onaylandı" → RandevuDurumu.Onaylandi
    private static RandevuDurumu? DurumCoz(string metin)
    {
        if (Enum.TryParse<RandevuDurumu>(metin.Trim(), ignoreCase: true, out var d) && Enum.IsDefined(d)) return d;
        foreach (var deger in Enum.GetValues<RandevuDurumu>())
            if (string.Compare(RandevuDurumMakinesi.Ad(deger), metin.Trim(), Tr, CompareOptions.IgnoreCase) == 0) return deger;
        return null;
    }

    private static string RandevuSatiri(Randevu r)
    {
        var satir = $"- #{r.Id} | {r.BaslangicZamani.ToString("dd.MM.yyyy ddd HH:mm", Tr)}-{r.BitisZamani:HH:mm} | {r.EvcilHayvan.Ad} | " +
                    $"{r.Hizmet.Ad} | {r.Veteriner.TamAd} | {RandevuDurumMakinesi.Ad(r.Durum)} | {Para(r.Ucret)}";
        if (r.Durum == RandevuDurumu.Reddedildi && !string.IsNullOrWhiteSpace(r.RedNedeni)) satir += $" | Red nedeni: {r.RedNedeni}";
        return satir;
    }

    private static string Para(decimal tutar) => tutar.ToString("0.##", Tr) + " TL";
}
