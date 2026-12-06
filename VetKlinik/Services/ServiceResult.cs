namespace VetKlinik.Services;

// Servis işleminin sonucu. MVC bunu ModelState hatasına, API HTTP koduna (404/400/409),
// MCP ise açıklayıcı metne çevirir.
public enum HataTuru
{
    Yok,
    Bulunamadi,   // 404 — kayıt yok ya da kullanıcıya ait değil
    Gecersiz,     // 400 — doğrulama / iş kuralı hatası
    Cakisma       // 409 — başka kayıtla çakışma, bağlı kayıt varken silme vb.
}

public class ServiceResult
{
    public bool Basarili { get; init; }
    public string? Hata { get; init; }
    public HataTuru Tur { get; init; }

    public static ServiceResult Ok() => new() { Basarili = true };
    public static ServiceResult Bulunamadi(string hata = "Kayıt bulunamadı.") => new() { Hata = hata, Tur = HataTuru.Bulunamadi };
    public static ServiceResult Gecersiz(string hata) => new() { Hata = hata, Tur = HataTuru.Gecersiz };
    public static ServiceResult Cakisma(string hata) => new() { Hata = hata, Tur = HataTuru.Cakisma };
}

// Başarılı olduğunda oluşturulan kaydı da döndüren sürüm (ör. yeni randevu — API 201 + Id için)
public class ServiceResult<T> : ServiceResult
{
    public T? Veri { get; init; }

    public static ServiceResult<T> Ok(T veri) => new() { Basarili = true, Veri = veri };
    public static ServiceResult<T> Hatali(ServiceResult hata) => new() { Hata = hata.Hata, Tur = hata.Tur };
}
