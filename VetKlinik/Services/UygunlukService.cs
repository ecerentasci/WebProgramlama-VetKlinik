using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class UygunlukService : IUygunlukService
{
    public const int AdimDakika = 15;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly AppDbContext _context;
    private readonly TimeProvider _zaman; // testlerde sabit bir "şimdi" verilebilsin diye

    public UygunlukService(AppDbContext context, TimeProvider zaman)
    {
        _context = context;
        _zaman = zaman;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    // İki zaman aralığı kesişiyor mu? [aBas, aBit) ile [bBas, bBit).
    // Uç uca gelen randevular (10:00-10:15 ve 10:15-10:30) çakışmaz.
    public static bool Cakisiyor(DateTime aBas, DateTime aBit, DateTime bBas, DateTime bBit)
        => aBas < bBit && aBit > bBas;

    public async Task<ServiceResult> KontrolEtAsync(int veterinerId, int hizmetId, int evcilHayvanId, DateTime baslangic, int? haricRandevuId = null)
    {
        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet == null) return ServiceResult.Bulunamadi("Hizmet bulunamadı.");

        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return ServiceResult.Bulunamadi("Veteriner bulunamadı.");

        // Kural: hekim bu hizmeti verebiliyor olmalı
        var hizmetiVeriyor = await _context.VeterinerHizmetler
            .AnyAsync(vh => vh.VeterinererId == veterinerId && vh.HizmetId == hizmetId);
        if (!hizmetiVeriyor)
            return ServiceResult.Gecersiz($"{veteriner.TamAd} \"{hizmet.Ad}\" hizmetini vermiyor.");

        // Kural: bitiş = başlangıç + hizmet süresi
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // Kural: geçmiş zamana randevu alınamaz
        if (baslangic <= Simdi)
            return ServiceResult.Gecersiz("Geçmiş bir zamana randevu alınamaz.");

        var gun = baslangic.DayOfWeek;
        var gunAdi = Tr.DateTimeFormat.GetDayName(gun);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        // Kural: klinik o gün açık olmalı ve randevu çalışma saatleri içinde kalmalı
        var klinikSaati = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(c => c.KlinikId == veteriner.KlinikId && c.Gun == gun);
        if (klinikSaati == null || klinikSaati.Kapali)
            return ServiceResult.Gecersiz($"Klinik {gunAdi} günleri kapalıdır.");

        if (bitis.Date != baslangic.Date || basSaat < klinikSaati.AciliseSaati || bitSaat > klinikSaati.KapanisSaati)
        {
            var enGec = klinikSaati.KapanisSaati.AddMinutes(-hizmet.SureDakika);
            return ServiceResult.Gecersiz(
                $"Klinik {gunAdi} günleri {klinikSaati.AciliseSaati:HH\\:mm}-{klinikSaati.KapanisSaati:HH\\:mm} arasında açıktır. " +
                $"{hizmet.Ad} {hizmet.SureDakika} dakika sürdüğü için en son başlangıç saati {enGec:HH\\:mm}.");
        }

        // Kural: randevu hekimin o günkü müsaitlik aralıklarından birinin tamamen içinde olmalı
        var araliklar = await _context.VeterinerMusaitliklar
            .Where(m => m.VeterinererId == veterinerId && m.Gun == gun)
            .ToListAsync();
        if (araliklar.Count == 0)
            return ServiceResult.Gecersiz($"{veteriner.TamAd} {gunAdi} günleri çalışmıyor.");

        if (!araliklar.Any(m => m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati))
        {
            var saatler = string.Join(", ", araliklar.OrderBy(a => a.BaslangicSaati)
                .Select(a => $"{a.BaslangicSaati:HH\\:mm}-{a.BitisSaati:HH\\:mm}"));
            return ServiceResult.Gecersiz(
                $"{veteriner.TamAd} {gunAdi} günü {saatler} arasında çalışıyor. " +
                $"{basSaat:HH\\:mm}-{bitSaat:HH\\:mm} randevusu bu aralığa sığmıyor.");
        }

        // Kural: hekimin bekleyen/onaylı başka randevusuyla kesişmemeli
        var hekimCakisan = await AktifRandevular(haricRandevuId)
            .Where(r => r.VeterinererId == veterinerId && r.BaslangicZamani < bitis && r.BitisZamani > baslangic)
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();
        if (hekimCakisan != null)
        {
            var oneri = await EnYakinBosSaatAsync(veterinerId, hizmetId, baslangic, evcilHayvanId, haricRandevuId);
            return ServiceResult.Cakisma(
                $"{veteriner.TamAd} {hekimCakisan.BaslangicZamani:HH\\:mm}-{hekimCakisan.BitisZamani:HH\\:mm} arasında başka bir randevuda. " +
                (oneri.HasValue ? $"En yakın boş saat {oneri.Value:HH\\:mm}." : "Bu gün için başka boş saat kalmadı."));
        }

        // Kural: aynı hayvanın aynı saatte başka randevusu olmamalı (başka hekimde bile)
        var hayvanCakisan = await AktifRandevular(haricRandevuId)
            .Include(r => r.EvcilHayvan)
            .Where(r => r.EvcilHayvanId == evcilHayvanId && r.BaslangicZamani < bitis && r.BitisZamani > baslangic)
            .FirstOrDefaultAsync();
        if (hayvanCakisan != null)
        {
            return ServiceResult.Cakisma(
                $"{hayvanCakisan.EvcilHayvan.Ad} adlı hayvanın {hayvanCakisan.BaslangicZamani:HH\\:mm}-{hayvanCakisan.BitisZamani:HH\\:mm} " +
                "arasında başka bir randevusu var.");
        }

        return ServiceResult.Ok();
    }

    public async Task<List<HekimUygunlugu>> UygunHekimlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? evcilHayvanId = null, int? haricRandevuId = null)
    {
        // Hizmeti veren hekimler (LINQ ile filtre); her biri için aynı saat hesabı yapılır
        var hekimler = await _context.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();

        var sonuc = new List<HekimUygunlugu>();
        foreach (var hekim in hekimler)
        {
            var saatler = await UygunSaatlerAsync(hekim.Id, hizmetId, tarih, evcilHayvanId, haricRandevuId);
            if (saatler.Count > 0) sonuc.Add(new HekimUygunlugu(hekim.Id, hekim.TamAd, saatler));
        }
        return sonuc;
    }

    public async Task<List<TimeOnly>> UygunSaatlerAsync(int veterinerId, int hizmetId, DateOnly tarih, int? evcilHayvanId = null, int? haricRandevuId = null)
    {
        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hizmet == null || veteriner == null) return [];

        var hizmetiVeriyor = await _context.VeterinerHizmetler
            .AnyAsync(vh => vh.VeterinererId == veterinerId && vh.HizmetId == hizmetId);
        if (!hizmetiVeriyor) return [];

        var gun = tarih.DayOfWeek;
        var klinikSaati = await _context.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(c => c.KlinikId == veteriner.KlinikId && c.Gun == gun);
        if (klinikSaati == null || klinikSaati.Kapali) return [];

        var araliklar = await _context.VeterinerMusaitliklar
            .Where(m => m.VeterinererId == veterinerId && m.Gun == gun)
            .ToListAsync();

        // O gün dolu olan zamanlar: hekimin randevuları + (verildiyse) hayvanın randevuları
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var dolu = await AktifRandevular(haricRandevuId)
            .Where(r => (r.VeterinererId == veterinerId || (evcilHayvanId != null && r.EvcilHayvanId == evcilHayvanId))
                && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var simdi = Simdi;
        var sonuc = new SortedSet<TimeOnly>();
        foreach (var aralik in araliklar)
        {
            // Hekimin çalıştığı aralık ile kliniğin açık olduğu aralığın kesişimi taranır
            var basDk = Dakika(aralik.BaslangicSaati > klinikSaati.AciliseSaati ? aralik.BaslangicSaati : klinikSaati.AciliseSaati);
            var bitDk = Dakika(aralik.BitisSaati < klinikSaati.KapanisSaati ? aralik.BitisSaati : klinikSaati.KapanisSaati);

            for (var dk = basDk; dk + hizmet.SureDakika <= bitDk; dk += AdimDakika)
            {
                var slotBas = gunBasi.AddMinutes(dk);
                var slotBit = slotBas.AddMinutes(hizmet.SureDakika);

                if (slotBas <= simdi) continue; // geçmiş saat
                if (dolu.Any(d => Cakisiyor(slotBas, slotBit, d.BaslangicZamani, d.BitisZamani))) continue;

                sonuc.Add(TimeOnly.FromDateTime(slotBas));
            }
        }

        return sonuc.ToList();
    }

    // Çakışma mesajındaki öneri: istenen saatten sonraki ilk boş saat, yoksa önceki en yakın boş saat
    private async Task<TimeOnly?> EnYakinBosSaatAsync(int veterinerId, int hizmetId, DateTime istenen, int evcilHayvanId, int? haricRandevuId)
    {
        var saatler = await UygunSaatlerAsync(veterinerId, hizmetId, DateOnly.FromDateTime(istenen), evcilHayvanId, haricRandevuId);
        if (saatler.Count == 0) return null;

        var istenenSaat = TimeOnly.FromDateTime(istenen);
        var sonraki = saatler.Where(s => s > istenenSaat).ToList();
        return sonraki.Count > 0 ? sonraki.First() : saatler.Last();
    }

    // Saati dolduran randevular: Bekliyor ve Onaylandı (reddedilen/iptal edilen saat boşalır)
    private IQueryable<Randevu> AktifRandevular(int? haricRandevuId)
    {
        var haric = haricRandevuId ?? 0;
        return _context.Randevular.Where(r =>
            r.Id != haric && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
    }

    private static int Dakika(TimeOnly saat) => saat.Hour * 60 + saat.Minute;
}
