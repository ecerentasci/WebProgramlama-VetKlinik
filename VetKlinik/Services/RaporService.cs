using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models.Entities;

namespace VetKlinik.Services;

public class RaporService : IRaporService
{
    private readonly AppDbContext _context;

    public RaporService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<HizmetOzetDto>> HizmetOzetAsync(DateTime? baslangic, DateTime? bitis)
    {
        var sorgu = _context.Randevular.AsQueryable();
        if (baslangic.HasValue)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.Date);
        if (bitis.HasValue)
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.Date.AddDays(1));

        // Ciroya yalnızca gerçekleşen / gerçekleşecek randevular girer (Onaylandı, Tamamlandı).
        // Bekleyen, reddedilen ve iptal edilenler toplam sayıda görünür ama ciroya eklenmez.
        // Ucret randevu anındaki fiyatın kopyası olduğu için hizmet fiyatı değişse de rapor doğru kalır.
        // GroupBy + Count + Sum veritabanında (SQL GROUP BY) çalışır
        var ozet = await sorgu
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
            .Select(g => new HizmetOzetDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi),
                g.Sum(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)))
            .ToListAsync();

        // SQLite decimal sütuna göre sıralayamadığı için sıralama bellekte yapılır
        return ozet.OrderByDescending(x => x.Ciro).ThenBy(x => x.HizmetAdi).ToList();
    }
}
