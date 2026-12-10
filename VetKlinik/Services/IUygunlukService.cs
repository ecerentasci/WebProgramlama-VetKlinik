namespace VetKlinik.Services;

// Randevu zamanının uygunluğu: hekim-hizmet eşleşmesi, klinik çalışma saatleri, hekim müsaitliği,
// hekim ve hayvan için çakışma, geçmiş zaman. MVC, API ve MCP aynı kontrolü kullanır.
public interface IUygunlukService
{
    // Verilen başlangıç zamanı için bütün kuralları kontrol eder; uygun değilse nedeni Türkçe mesajla döner.
    // haricRandevuId: randevunun saati değiştirilirken kendisiyle çakışma sayılmasın diye verilir.
    Task<ServiceResult> KontrolEtAsync(int veterinerId, int hizmetId, int evcilHayvanId, DateTime baslangic, int? haricRandevuId = null);

    // Bir gün için alınabilecek başlangıç saatleri (15 dakikalık adımlarla)
    Task<List<TimeOnly>> UygunSaatlerAsync(int veterinerId, int hizmetId, DateOnly tarih, int? evcilHayvanId = null, int? haricRandevuId = null);

    // Bir gün ve hizmet için boş saati olan hekimler ve saatleri.
    // veterinerId verilirse yalnızca o hekime bakılır (randevu sihirbazı bunu kullanır).
    // doluDahil: dolu saatler de nedeniyle birlikte döner (randevu sihirbazı için)
    Task<List<HekimUygunlugu>> UygunHekimlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? evcilHayvanId = null, int? haricRandevuId = null, bool doluDahil = false);

    // Hekimin müsaitliği içinde olup randevuyla çakıştığı için alınamayan saatler.
    // Mesaj, KontrolEtAsync'in o saat için verdiği mesajın aynısıdır.
    Task<List<DoluSaat>> DoluSaatlerAsync(int veterinerId, int hizmetId, DateOnly tarih, int? evcilHayvanId = null, int? haricRandevuId = null);
}

// DoluSaatler yalnızca doluDahil istenince doldurulur; diğer durumlarda null
public record HekimUygunlugu(int VeterinerId, string TamAd, List<TimeOnly> Saatler, List<DoluSaat>? DoluSaatler = null);

public record DoluSaat(TimeOnly Saat, string Mesaj);
