# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** g231210085
- **Ad Soyad:** Ebrar Ceren Taşçı
- **Ders Grubu:** 2A
- **GitHub:** https://github.com/ecerentasci/WebProgramlama-VetKlinik

Sakarya Üniversitesi Web Programlama dersi dönem projesi.

## İçindekiler

1. [Proje Tanıtımı](#1-proje-tanıtımı)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve Çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Test Hesapları](#4-test-hesapları)
5. [Roller ve Yetkiler](#5-roller-ve-yetkiler)
6. [Veritabanı Modeli](#6-veritabanı-modeli)
7. [Ekran Görüntüleri](#7-ekran-görüntüleri)
8. [REST API](#8-rest-api)
9. [MCP Sunucusu](#9-mcp-sunucusu)
10. [Proje Yapısı](#10-proje-yapısı)
11. [Testler](#11-testler)

---

## 1. Proje Tanıtımı

Bir veteriner kliniğinin randevu ve hasta takibini yapan web uygulaması. Hayvan sahipleri evcil hayvanlarını
kaydeder, uygun saati görerek randevu alır, aşı takvimini ve muayene geçmişini izler. Veteriner hekimler
kendilerine alınan randevuları onaylar veya reddeder, muayeneden sonra not yazar. Yönetici kliniği, hizmetleri,
hekimleri ve bütün kayıtları yönetir, hizmet bazında ciro raporunu görür.

Aynı iş kuralları üç yoldan kullanılır: web arayüzü (MVC), REST API ve MCP sunucusu.

### Özellikler

- Klinik çalışma saatleri (gün gün, kapalı günler), hizmetler (süre + ücret)
- Veteriner uzmanlıkları, verebildiği hizmetler ve haftalık müsaitlik saatleri
- Evcil hayvan kaydı (tür, ırk, doğum tarihi, kilo, cinsiyet, fotoğraf)
- Aşı kayıtları; yaklaşan (30 gün) ve gecikmiş aşıların renkli uyarısı
- Randevu sihirbazı: hayvan → hizmet → hekim → tarih → **boş ve dolu saatler (AJAX)** → onay; dolu saate tıklanınca çakışma nedeni
- Müsaitlik ve çakışma kontrolü (hizmet süresi dahil); uygun değilse nedeni ve en yakın boş saat
- Onay mekanizması: Bekliyor → Onaylandı / Reddedildi (nedenli) → Tamamlandı, İptal
- Tamamlanan randevuya muayene notu (teşhis, bulgular, tedavi, reçete, ölçülen kilo)
- Admin dashboard: sayılar, bugünün randevuları, hizmet bazında randevu ve ciro grafiği
- Koyu tema (Bootstrap 5.3 `data-bs-theme="dark"`); renkler `site.css` değişkenlerinde, metin kontrastı WCAG AA
- REST API (Swagger belgeli) ve MCP sunucusu

### Ödev gereksinimlerinin karşılığı

| Gereksinim | Nerede |
|---|---|
| Klinik, çalışma saatleri, hizmet (süre / ücret) | Admin → Klinik Yönetimi, Hizmet Yönetimi |
| Hekim, uzmanlık, verdiği hizmetler, müsaitlik | Admin → Veteriner Yönetimi, Uzmanlık Yönetimi, Müsaitlik |
| Üyelik, birden fazla hayvan, aşı kayıtları | Kayıt Ol, Hayvanlarım, aşı geçmişi |
| Muayene notu | Veteriner paneli → tamamlanan randevu |
| Randevu, çakışma uyarısı (hizmet süresi dahil) | Randevu Al sihirbazı, [kurallar](#randevu-kuralları-ve-çakışma-algoritması) |
| Onay mekanizması (Bekliyor → Onaylandı / Reddedildi) | Veteriner paneli, Admin → Randevular |
| REST API, LINQ filtreleme, DTO, durum kodları | [8. REST API](#8-rest-api) |
| MCP sunucusu (7 araç, 2'si veri yazar), yetkilendirme | [9. MCP Sunucusu](#9-mcp-sunucusu) |
| CRUD (Klinik, Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu) | `Areas/Admin` (hepsi), üye için kendi hayvanları ve aşıları |
| İstemci + sunucu doğrulaması | jQuery Validation + `ModelState` ve servis kuralları ([Güvenlik](#güvenlik)) |
| Admin paneli, kayıt sayfası, 3 rol | [4. Test Hesapları](#4-test-hesapları), [5. Roller ve Yetkiler](#5-roller-ve-yetkiler) |
| Authorization (id değiştirerek başkasının kaydı görülemez) | Servis katmanında sahiplik filtresi, başkasının kaydı için 404 |
| Gizli bilgi depoda yok | [Gizli bilgiler](#gizli-bilgiler) |

### Randevu kuralları ve çakışma algoritması

Kurallar `Services/UygunlukService.cs` ve `Services/RandevuService.cs` içindedir. Randevu oluşturulurken:

1. Hizmet aktif olmalı ve hekim bu hizmeti **verebiliyor** olmalı.
2. Bitiş = başlangıç + **hizmet süresi**.
3. Başlangıç **geçmişte** olamaz.
4. Klinik o gün **açık** olmalı, aralık **çalışma saatleri** içinde kalmalı.
5. Aralık, hekimin o günkü **müsaitlik aralıklarından birine** tamamen sığmalı.
6. Hekimin **Bekliyor / Onaylandı** durumundaki başka bir randevusuyla **çakışmamalı**.
7. Aynı **hayvanın** aynı saatte başka randevusu olmamalı.
8. Hayvan randevuyu alan **üyeye ait** olmalı.

İki aralık `[aBas, aBit)` ve `[bBas, bBit)` için çakışma koşulu: `aBas < bBit && aBit > bBas`.
Uç uca randevular (10:00-10:15 ve 10:15-10:30) çakışmaz. Uygun saatler 15 dakikalık adımlarla taranır.
Kontrol ve kayıt aynı veritabanı transaction'ında yapılır.

```mermaid
stateDiagram-v2
    [*] --> Bekliyor: randevu alındı
    Bekliyor --> Onaylandi: hekim / admin
    Bekliyor --> Reddedildi: hekim / admin (neden zorunlu)
    Bekliyor --> IptalEdildi: sahip / admin
    Onaylandi --> Tamamlandi: hekim / admin
    Onaylandi --> IptalEdildi: sahip / admin
```

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC, **.NET 10** |
| Veritabanı | **SQLite**, Entity Framework Core (Code First, migration), LINQ |
| Kimlik | ASP.NET Core Identity (3 rol), çerez; MCP için özel `McpToken` şeması |
| API | `[ApiController]`, DTO, ProblemDetails, Swagger (Swashbuckle) |
| MCP | `ModelContextProtocol.AspNetCore` (Streamable HTTP) |
| Arayüz | Bootstrap 5 (koyu tema), Bootstrap Icons, jQuery, jQuery Validation, Chart.js |
| Test | xUnit, SQLite in-memory |

## 3. Kurulum ve Çalıştırma

Gerekenler: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/ecerentasci/WebProgramlama-VetKlinik.git
cd WebProgramlama-VetKlinik/VetKlinik
dotnet run
```

| | Adres |
|---|---|
| Uygulama (`http` profili, varsayılan) | **http://localhost:5104** |
| Uygulama (`https` profili: `dotnet run --launch-profile https`) | **https://localhost:7154** ve http://localhost:5104 |
| Swagger (yalnızca Development ortamında açık) | **http://localhost:5104/swagger** |

- İlk çalıştırmada `vetklinik.db` oluşturulur, **migration'lar otomatik uygulanır** ve örnek veriler (seed) eklenir.
  Elle uygulamak için: `dotnet tool install --global dotnet-ef` ve `dotnet ef database update`.
- Veritabanını sıfırlamak için uygulamayı durdurup `vetklinik.db*` dosyalarını silin ve yeniden çalıştırın.

### Gizli bilgiler

Depoda parola veya anahtar yoktur; `appsettings.json` yalnızca parolasız SQLite bağlantı dizesini
(`Data Source=vetklinik.db`) içerir. Farklı bir ayar gerekirse depoya değil user-secrets'a yazılır
(proje `UserSecretsId` içerir):

```bash
cd VetKlinik
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=/baska/bir/yol/vetklinik.db"
```

MCP erişim anahtarları veritabanında yalnızca SHA-256 hash'i olarak tutulur.

## 4. Test Hesapları

Hesapların hepsi `Data/SeedData.cs` tarafından oluşturulur ve **hepsinin şifresi `sau`**'dur.

| Rol | E-posta | Şifre | Kişi / veriler |
|---|---|---|---|
| Admin | `g231210085@sakarya.edu.tr` | `sau` | Yönetici |
| Veteriner | `vet1@clinic.com` | `sau` | Dr. Ahmet Yılmaz — Küçük Hayvan, Cerrahi |
| Veteriner | `vet2@clinic.com` | `sau` | Dr. Ayşe Kaya — Küçük Hayvan, Dermatoloji |
| Veteriner | `vet3@clinic.com` | `sau` | Dr. Mehmet Demir — Kardiyoloji |
| Uye | `uye1@clinic.com` | `sau` | Zeynep Çelik — hayvanları: Pamuk (Id 1), Mavi (Id 2) |
| Uye | `uye2@clinic.com` | `sau` | Emre Sözer — hayvanları: Pamuk (Id 3), Sarı (Id 4) |

Seed, çalıştığı güne göre her durumdan (Bekliyor, Onaylandı, Reddedildi, Tamamlandı) randevu ve yaklaşan /
gecikmiş aşı örnekleri ekler. Siteden kayıt olan yeni kullanıcı otomatik olarak **Uye** rolü alır.

## 5. Roller ve Yetkiler

| İşlem | Uye | Veteriner | Admin |
|---|---|---|---|
| Evcil hayvan / aşı kaydı ekle, düzenle, sil | Yalnızca kendi hayvanları | Hastasına aşı ekler | Hepsi |
| Randevu al | Kendi hayvanı için | — | Herkes adına |
| Randevu gör | Kendi hayvanlarınınki | Kendisine alınanlar | Hepsi |
| Onayla / reddet / tamamla | — | Yalnızca kendi randevusu | Hepsi |
| İptal | Kendi randevusu | — | Hepsi |
| Muayene notu | Okur | Kendi randevusuna yazar | Hepsi |
| Klinik, hizmet, hekim, uzmanlık yönetimi (`Areas/Admin`) | — | — | Evet |
| Hizmet / ciro raporu | — | — | Evet |
| MCP erişim anahtarı (Profilim) | Evet | Evet | — |

### Güvenlik

- **IDOR koruması servis katmanında:** Sorgular giriş yapan kullanıcıya göre filtrelenir
  (`Where(h => h.Id == id && h.SahipId == userId)`). Başkasının kaydı istendiğinde **404** döner; kaydın var
  olduğu bile sızdırılmaz. MVC, API ve MCP aynı servisleri kullandığı için üçü de korunur.
- `SahipId` formdan değil oturumdaki kullanıcıdan atanır.
- Bütün MVC POST action'larında `[ValidateAntiForgeryToken]`. Çerezle çalışan API yalnızca `application/json` kabul eder.
- API'de oturum yoksa **401**, rol yetmiyorsa **403** (yönlendirme yapılmaz).
- **Hesap kilidi:** 5 hatalı şifreden sonra hesap 5 dakika kilitlenir (Identity lockout). Site ve API aynı kuralı
  uygular; kilitliyken API **429** döner.
- Doğrulama hem istemcide (jQuery Validation) hem sunucuda (`ModelState`, servis kuralları). Aynı kural ve mesaj iki
  tarafta da vardır:
  - Doğum tarihi ve aşı tarihi gelecekte olamaz.
  - Sonraki doz, yapıldığı tarihten sonra olmalıdır.
  - Kilo 0.1-500 kg arasında olmalıdır.
  - Ücret ve süre aralık içinde olmalıdır.
  - Telefon ve e-posta biçimi kontrol edilir.
- Servis kuralları:
  - Bir hekimin ve kliniğin her gün için tek müsaitlik / çalışma saati kaydı olur; eklemede de düzenlemede de
    kontrol edilir.
  - Bir üyenin iki hayvanı aynı adı taşıyamaz (büyük/küçük harf fark etmez).
- Bağlı kaydı olan klinik, hekim, hizmet, hayvan veya uzmanlık silinmez; kullanıcıya nedeni gösterilir. Olmayan
  kayıt için **404** döner.
- Formlarda çift gönderim koruması: gönder butonu tıklandıktan sonra kilitlenir.
- Fotoğraf yüklemede uzantı, içerik tipi, dosya imzası ve en fazla 2 MB kontrolü; dosya adı GUID.
- Açık yönlendirmeye karşı `Url.IsLocalUrl`; güvenlik başlıkları; Production'da hata ayrıntısı ve Swagger kapalı.

## 6. Veritabanı Modeli

```mermaid
erDiagram
    AppUser ||--o{ EvcilHayvan : "sahibidir"
    AppUser ||--o| Veteriner : "hesabıdır"
    AppUser ||--o{ McpErisimAnahtari : "üretir"
    Klinik ||--o{ KlinikCalismaSaati : "çalışma saatleri"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalıştırır"
    Veteriner ||--o{ VeterinerUzmanlik : "uzmanlıkları"
    UzmanlikAlani ||--o{ VeterinerUzmanlik : "hekimleri"
    Veteriner ||--o{ VeterinerHizmet : "verdiği hizmetler"
    Hizmet ||--o{ VeterinerHizmet : "veren hekimler"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmet"
    Randevu ||--o| MuayeneNotu : "muayene notu"
    Veteriner ||--o{ MuayeneNotu : "yazar"

    AppUser {
        string Id PK
        string Email
        string Ad
        string Soyad
        string Telefon
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        bool Aktif
    }
    KlinikCalismaSaati {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeOnly AciliseSaati
        TimeOnly KapanisSaati
        bool Kapali
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
        bool Aktif
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string UserId FK
        int KlinikId FK
        string Unvan
        string Ad
        string Soyad
    }
    VeterinerUzmanlik {
        int VeterinererId PK, FK
        int UzmanlikAlaniId PK, FK
    }
    VeterinerHizmet {
        int VeterinererId PK, FK
        int HizmetId PK, FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinererId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        DateTime DogumTarihi
        decimal Kilo
        Cinsiyet Cinsiyet
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinererId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        decimal Ucret
        RandevuDurumu Durum
        string RedNedeni
        string SahipNotu
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        int VeterinererId FK
        string Teshis
        string Tedavi
        decimal KiloOlcumu
    }
    McpErisimAnahtari {
        int Id PK
        string UserId FK
        string Hash UK
        string Onek
        string Ad
        bool IptalEdildi
    }
```

`AppUser` Identity kullanıcısıdır. Üye ise evcil hayvanların sahibidir (`EvcilHayvan.SahipId`); veteriner ise bir
`Veteriner` profiline bağlıdır. Veterinerin uzmanlıkları ve verebildiği hizmetler, bileşik anahtarlı
`VeterinerUzmanlik` ve `VeterinerHizmet` ara tablolarıyla tutulan çoka-çok ilişkilerdir. `Randevu`; hayvan, hekim ve
hizmeti bağlar. Hizmetin ücreti randevu anında `Randevu.Ucret` alanına kopyalanır, böylece fiyat sonradan değişse
de geçmiş ciro doğru kalır. Randevusu olan hayvan, hekim veya hizmet ile hekimi olan klinik silinemez (`DeleteBehavior.Restrict`); hayvan
silinince aşı kayıtları da silinir (`Cascade`). `Randevu (VeterinererId, BaslangicZamani)` üzerinde index ve
`McpErisimAnahtari.Hash` üzerinde unique index vardır.

## 7. Ekran Görüntüleri

![Ana sayfa](docs/01-anasayfa.png)
*Ana sayfa: veritabanından gelen hizmet ve hekim kartları.*

![Randevu alma sihirbazı](docs/02-randevu-al.png)
*Randevu alma sihirbazı: hayvan, hizmet, hekim ve tarih seçildikten sonra AJAX ile gelen boş saatler; dolu saatler soluk ve üstü çizili görünür.*

![Çakışma uyarısı](docs/03-cakisma-uyarisi.png)
*Dolu (üstü çizili) bir saate tıklandığında sihirbazın içinde çıkan uyarı: hekimin meşgul olduğu aralık ve en yakın boş saat. Hizmet süresi hesaba katılır (10:00'daki 60 dakikalık randevu 10:00-10:45 arası 15 dakikalık saatleri doldurur). Mesaj, randevu kaydedilirken çalışan sunucu kontrolünün (`UygunlukService.KontrolEtAsync`) aynısından gelir; başka kullanıcının hayvanı veya kişisel bilgisi gösterilmez. Form iki sekmede aynı anda gönderilirse de aynı uyarı çıkar.*

![Veteriner paneli](docs/04-veteriner-paneli.png)
*Veterinerin kendisine alınan randevuları onayladığı / gerekçeyle reddettiği ekran.*

![Admin dashboard](docs/05-admin-paneli.png)
*Admin dashboard: özet sayılar, bugünün randevuları ve hizmet bazında ciro grafiği.*

![Swagger: giriş isteği](docs/06-swagger.png)
![Swagger: randevu oluşturma (201)](docs/06-02swagger.png)
*Swagger arayüzünde iki istek: `POST /api/hesap/giris` ile oturum açma (200) ve ardından `POST /api/randevular` ile randevu oluşturma (201 Created, randevu "Bekliyor" durumunda).*

MCP Inspector görüntüsü [MCP Sunucusu](#9-mcp-sunucusu) bölümündedir.

## 8. REST API

Bütün uçlar `Controllers/Api/` altındadır. API **entity değil DTO** döndürür (`Dtos/` klasörü; dönüşümler
`Dtos/DtoDonusumleri.cs`). Hatalar **ProblemDetails** (RFC 7807) biçimindedir: servisten gelen hata türü
`ApiTemelController.HataSonucu` ile 400 / 404 / 409 koduna çevrilir. Model doğrulama hataları `[ApiController]`
tarafından otomatik 400 olarak döner. Kimlik doğrulama site çereziyle yapılır; tarayıcı dışından denemek için
önce `POST /api/hesap/giris` çağrılır. Örnek istekler: [`VetKlinik/VetKlinik.http`](VetKlinik/VetKlinik.http).

| Metot | Yol | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler` | Herkes | Aktif hizmetler | 200 |
| GET | `/api/hizmetler/{id}` | Herkes | Tek hizmet (pasifse 404) | 200, 404 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=&klinikId=` | Herkes | Hekimler; **LINQ filtreleme** (uzmanlık, hizmet, klinik) | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim | 200, 404 |
| GET | `/api/uygunluk?hizmetId=&tarih=&veterinerId=&evcilHayvanId=&doluSaatler=` (eşdeğeri: `/api/veterinerler/uygun`) | Herkes | O gün o hizmet için boş saati olan hekimler ve saatleri; **LINQ ile** müsaitlik ve çakışan randevu sorgusu. İsteğe bağlı `doluSaatler=true` verilirse her hekime `doluSaatler: [{ saat, mesaj }]` eklenir (randevu sihirbazı kullanır); verilmezse cevap eskisiyle aynıdır | 200, 400, 404 |
| GET | `/api/evcilhayvanlar` | Uye | Kendi hayvanları | 200, 401, 403 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Sahibi, hayvanın hekimi, Admin | Aşı geçmişi ve yaklaşan / gecikmiş aşılar (**LINQ** ile sıralama ve filtreleme) | 200, 401, 404 |
| GET | `/api/randevular?durum=&baslangic=&bitis=` | Giriş yapmış | Görebildiği randevular; **LINQ filtreleme** (durum, tarih aralığı) | 200, 401 |
| GET | `/api/randevular/{id}` | Giriş yapmış | Tek randevu (başkasınınki 404) | 200, 401, 404 |
| POST | `/api/randevular` | Uye, Admin | Randevu oluşturur (Bekliyor) | 201, 400, 401, 403, 404, 409 |
| PUT | `/api/randevular/{id}/durum` | Onay / red / tamamlama: hekimi veya Admin; iptal: sahibi veya Admin | Durum değiştirir | 204, 400, 401, 404 |
| DELETE | `/api/randevular/{id}` | Admin | Randevuyu siler | 204, 401, 403, 404 |
| GET | `/api/raporlar/hizmet-ozet?baslangic=&bitis=` | Admin | Hizmet bazında randevu sayısı ve ciro (**LINQ** `GroupBy`, `Count`, `Sum`) | 200, 400, 401, 403 |
| POST | `/api/hesap/giris` | Herkes | E-posta + şifre ile çerez alır (5 hatalı denemede hesap 5 dk kilitlenir) | 200, 400, 401, 429 |
| GET | `/api/hesap/ben` | Giriş yapmış | Kullanıcı ve rolleri | 200, 401 |
| POST | `/api/hesap/cikis` | Giriş yapmış | Oturumu kapatır | 204 |

**409 Conflict** yalnızca `POST /api/randevular` için kullanılır: istenen saat dolu olduğunda döner.

### Örnek 1: giriş

```http
POST /api/hesap/giris
Content-Type: application/json

{ "email": "uye1@clinic.com", "sifre": "sau" }
```

### Örnek 2: randevu oluşturma — 201 Created

```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-21T14:00:00",
  "sahipNotu": "Kontrol muayenesi"
}
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5104/api/randevular/11
Content-Type: application/json
```

```json
{
  "id": 11,
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "veterinerId": 1,
  "veterinerAdi": "Dr. Ahmet Yılmaz",
  "baslangic": "2026-12-21T14:00:00",
  "bitis": "2026-12-21T14:15:00",
  "sureDakika": 15,
  "ucret": 150.0,
  "durum": "Bekliyor",
  "redNedeni": null,
  "sahipNotu": "Kontrol muayenesi"
}
```

`bitis`, hizmet süresinden (Muayene 15 dk) hesaplanır; `ucret` hizmetten kopyalanır.

### Örnek 3: aynı saate ikinci randevu — 409 Conflict

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 2, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-21T14:00:00" }
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Randevu uygun değil",
  "status": 409,
  "detail": "Dr. Ahmet Yılmaz 14:00-14:15 arasında başka bir randevuda. En yakın boş saat 14:15."
}
```

### Örnek 4: olmayan veya başkasına ait kayıt — 404 Not Found

```http
GET /api/randevular/9999
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404
}
```

Cevaplarda ayrıca `traceId` alanı bulunur. Örneklerdeki Id ve tarihler, seed'in oluşturulduğu güne göre değişir.

## 9. MCP Sunucusu

Uygulama, asistan uygulamalarının (MCP istemcileri) kullanıcının verisine güvenli şekilde erişebilmesi için
`/mcp` adresinde bir MCP sunucusu (Streamable HTTP, stateless) sunar.

MCP araçları (`Mcp/VetKlinikAraclari.cs`) kendi iş kuralı içermez; MVC ve REST API controller'larının kullandığı
**aynı servisleri** çağırır: `IHizmetService`, `IEvcilHayvanService`, `IUygunlukService` ve `IRandevuService`.
Böylece çakışma kontrolü ve sahiplik (IDOR) kontrolü üç arayüzde de aynı koddan geçer. Erişim anahtarları
`IMcpAnahtarService` ile doğrulanır.

### Yetkilendirme

1. Uye veya Veteriner hesabıyla giriş yapın → sağ üstte adınız → **Profilim** → **MCP Erişim Anahtarı**.
2. Anahtara bir ad verip **Anahtar Oluştur**'a basın. Anahtar (`vk_...`) yalnızca bu an bir kez gösterilir;
   veritabanında yalnızca SHA-256 hash'i saklanır. Anahtar aynı sayfadan iptal edilebilir.
3. İstemci her istekte `Authorization: Bearer <ANAHTARINIZ>` başlığını gönderir. `McpToken` kimlik doğrulama
   şeması (`Mcp/McpTokenAuthenticationHandler.cs`) anahtarın hash'ini arar ve kullanıcıyı rolleriyle birlikte
   tanır. Anahtarsız, hatalı veya iptal edilmiş anahtarla gelen istek **401** alır.

### Araçlar

| Araç | Parametreler | Açıklama | Veri yazar mı |
|---|---|---|---|
| `hizmetleri_listele` | — | Aktif hizmetler: hizmetId, ad, süre, ücret | Hayır |
| `hayvanlarim` | — | Kullanıcının evcil hayvanları | Hayır |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd), `veterinerId?` | O gün boş saati olan hekimler ve boş saatleri | Hayır |
| `asi_takvimi` | `hayvanAdi` (ad veya Id) | Aşı geçmişi, sıradaki, yaklaşan ve gecikmiş aşılar | Hayır |
| `randevularim` | `durum?` | Kullanıcının randevuları (veteriner için kendisine alınanlar) | Hayır |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` (yyyy-MM-ddTHH:mm), `not?` | "Bekliyor" durumunda randevu oluşturur; uygun değilse nedenini ve aynı gün için alternatif boş saatleri söyler | **Evet** |
| `randevu_iptal` | `randevuId` | Kullanıcının kendi randevusunu iptal eder | **Evet** |

Başka bir kullanıcının hayvan adı veya randevu Id'si verilirse araç "bulunamadı" der.

### Örnek diyalog

> **Kullanıcı:** Pamuk'un bir sonraki aşısı ne zaman?
>
> **Asistan** → `asi_takvimi { "hayvanAdi": "Pamuk" }`
>
> *Araç cevabı:* `Sıradaki aşı: 5'li Karma Aşı — 28.12.2026 (20 gün sonra)` /
> `GECİKMİŞ: İç Parazit — 28.11.2026 tarihinde yapılmalıydı (10 gün geçti)` …
>
> **Asistan:** Pamuk'un sıradaki aşısı 5'li Karma Aşı, 28 Aralık'ta. Ayrıca İç Parazit dozu 10 gün gecikmiş görünüyor.
>
> **Kullanıcı:** Pazartesi saat 14:00'e Dr. Ahmet'ten muayene randevusu al.
>
> **Asistan** → `randevu_olustur { "hayvanAdi": "Pamuk", "hizmetId": 1, "veterinerId": 1, "tarihSaat": "2026-12-21T14:00" }`
>
> *Araç cevabı (saat doluysa):* `Randevu oluşturulamadı: Dr. Ahmet Yılmaz 14:00-14:15 arasında başka bir randevuda. En yakın boş saat 14:15.` + alternatif saatler

(Aşı tarihleri seed'in çalıştığı güne göredir: 5'li Karma +20 gün, İç Parazit −10 gün.)

### MCP Inspector ile test

1. Uygulamayı başlatın: `cd VetKlinik && dotnet run` (adres: `http://localhost:5104`).
2. Profilim sayfasından bir anahtar oluşturun ve kopyalayın.
3. Başka bir terminalde: `npx @modelcontextprotocol/inspector`
4. Açılan sayfada **Transport Type:** Streamable HTTP, **URL:** `http://localhost:5104/mcp`
5. **Authentication** bölümünde başlık adı `Authorization`, değeri `Bearer <ANAHTARINIZ>` → **Connect**.
6. **Tools → List Tools** → örneğin `asi_takvimi` seçin, `hayvanAdi` = `Pamuk` → **Run Tool**.

![MCP Inspector](docs/07-mcp-inspector.png)
*MCP Inspector'da `asi_takvimi` aracının çağrılması ve cevabı.*

### İstemci yapılandırması

VS Code (`.vscode/mcp.json`) — anahtar dosyaya yazılmaz, ilk bağlantıda sorulur:

```json
{
  "inputs": [
    { "type": "promptString", "id": "vetklinik-anahtar", "description": "VetKlinik MCP erişim anahtarı", "password": true }
  ],
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5104/mcp",
      "headers": { "Authorization": "Bearer ${input:vetklinik-anahtar}" }
    }
  }
}
```

Claude Desktop (`claude_desktop_config.json`) — `mcp-remote` köprüsüyle:

```json
{
  "mcpServers": {
    "vetklinik": {
      "command": "npx",
      "args": ["-y", "mcp-remote", "http://localhost:5104/mcp", "--header", "Authorization:${AUTH_HEADER}"],
      "env": { "AUTH_HEADER": "Bearer <ANAHTARINIZ>" }
    }
  }
}
```

## 10. Proje Yapısı

```
WebProgramlama-VetKlinik/
├─ VetKlinik.sln
├─ global.json
├─ docs/                        Ekran görüntüleri
├─ VetKlinik/                   Web uygulaması
│  ├─ Areas/Admin/              Admin paneli (Controllers + Views)
│  ├─ Controllers/              MVC controller'ları (Account, EvcilHayvan, Randevu, VeterinerPanel, Profil...)
│  │  └─ Api/                   REST API controller'ları
│  ├─ Data/                     AppDbContext, AppUser, SeedData
│  ├─ Dtos/                     API ve MCP'nin döndürdüğü DTO'lar, Entity→DTO dönüşümleri
│  ├─ Infrastructure/           Ondalık sayı model binder'ı, Türkçe Identity hata mesajları
│  ├─ Mcp/                      MCP araçları ve McpToken kimlik doğrulaması
│  ├─ Migrations/               EF Core migration'ları
│  ├─ Models/
│  │  ├─ Entities/              Veritabanı varlıkları
│  │  └─ ViewModels/            Form modelleri
│  ├─ Services/                 İş kuralları (servis katmanı)
│  ├─ Views/                    Razor view'leri
│  ├─ wwwroot/                  CSS, JS (randevu-sihirbazi.js, hizmet-raporu.js, site.js)
│  ├─ Program.cs
│  └─ VetKlinik.http            Örnek API istekleri
└─ VetKlinik.Tests/             xUnit testleri
```

```mermaid
flowchart LR
    B["Tarayıcı"] -- çerez --> MVC["MVC Controller'ları"]
    B -- "çerez (AJAX)" --> API["API Controller'ları"]
    M["MCP istemcisi"] -- "Bearer anahtar" --> MCP["MCP araçları"]
    MVC --> S["Servis katmanı (Services/)"]
    API --> S
    MCP --> S
    S --> DB[("SQLite / EF Core")]
```

## 11. Testler

Kök klasörde (`VetKlinik.sln`'nin bulunduğu yer):

```bash
dotnet test
```

`VetKlinik.Tests` projesi 70 xUnit testi içerir. Her test, SQLite in-memory veritabanıyla ve sabit bir "şimdi"
zamanıyla (`TimeProvider`) çalışır; sonuçlar çalıştırılan güne göre değişmez.

| Dosya | Kapsam |
|---|---|
| `UygunlukServiceTests.cs` | Çakışma formülü, hizmet süresi, uç uca randevular, müsaitlik / klinik saatleri, kapalı gün, geçmiş zaman, uygun saat listesi |
| `RandevuServiceTests.cs` | Ücretin kopyalanması, sahiplik, çift rezervasyon, durum geçişleri, başka hekimin onaylayamaması, red nedeni, muayene notu |
| `McpTests.cs` | Anahtarın hash'lenmesi ve iptali, araçların yalnızca kullanıcının verisini görmesi, randevu oluşturma ve çakışmada alternatif öneri |
| `VeterinerMusaitlikServiceTests.cs` | Müsaitlik düzenleme (okunduktan sonra güncelleme), düzenlemede aynı gün kontrolü, bitiş > başlangıç |
| `KlinikCalismaSaatiServiceTests.cs` | Kapanış > açılış, aynı gün kontrolü (ekleme ve düzenleme), başka kliniğin kaydına erişilememesi |
| `SilmeVeIsimKurallariTests.cs` | Aynı sahipte aynı isimli hayvan, hekimi olan kliniğin ve randevusu olan hizmet / hayvanın silinmemesi |
| `DoluSaatlerTests.cs` | Sihirbazdaki dolu saatler (hizmet süresi dahil), uyarı mesajının sunucudaki kontrolle aynı olması ve başka kullanıcının bilgisini sızdırmaması |
| `BugunTests.cs` | Bugün için geçmiş saatlerin boş/dolu listelerinde ve MCP'de çıkmaması (UTC+3 sabit saatle), panelde iptal/reddedilen randevuların gizlenmesi |
