# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci No: g231210085
- Ad Soyad: Ebrar Ceren Taşçı
- Ders Grubu: 2A
- GitHub: https://github.com/ecerentasci/WebProgramlama-VetKlinik

Veteriner kliniği için randevu yönetim sistemi. Hayvan sahibi randevu alır, veteriner onaylar, aşı takibi yapılır.

## Teknolojiler

ASP.NET Core 10 MVC, SQLite, Entity Framework Core, Bootstrap 5, jQuery, REST API, MCP.

## Kurulum

git clone https://github.com/ecerentasci/WebProgramlama-VetKlinik.git
cd WebProgramlama-VetKlinik/VetKlinik
dotnet run

Uygulama: https://localhost:5001

## Test Hesapları

Admin: g231210085@sakarya.edu.tr / sau

## Özellikler

Rol bazlı giriş, evcil hayvan kaydı, randevu alma ve yönetimi, aşı takvimi, muayene notları, REST API, MCP entegrasyonu.

## Proje Yapısı

Data/ - Veritabanı ve Entity'ler
Models/ - ViewModel'ler
Controllers/ - MVC ve API
Services/ - İş kuralları
Views/ - HTML
Areas/Admin/ - Admin paneli
wwwroot/ - CSS, JS

Veritabanı Modeli

Klinik (Ad, Adres, Telefon, Email, Aktif)
└─ KlinikCalismaSaati (Gun, Acilis, Kapanis, Kapali)
└─ Hizmet (Ad, Sure, Ucret, Aktif)
└─ Veteriner (Ad, Soyad, Unvan, Telefon, Biyografi)
   └─ AppUser (1-1 ilişki)
   └─ VeterinerUzmanlik (many-to-many: UzmanlikAlani)
   └─ VeterinerHizmet (many-to-many: Hizmet)
   └─ VeterinerMusaitlik (Gun, BaslangicSaati, BitisSaati)
   └─ Randevu
   └─ MuayeneNotu

AppUser
└─ EvcilHayvan (Ad, Tur, Irk, DogumTarihi, Kilo, Cinsiyet, FotografYolu)
   └─ AsiKaydi (AsiAdi, YapildigiTarih, SonrakiDozTarihi, Not)
   └─ Randevu (BaslangicZamani, BitisZamani, Ucret, Durum, RedNedeni)
      └─ MuayeneNotu (Teshis, Bulgular, Tedavi, ReceteVeOneri, KiloOlcumu)

McpErisimAnahtari
└─ AppUser (Yetkilendirme için)

## MCP Sunucusu

Uygulama, asistan uygulamalarının (MCP istemcileri) kullanıcının verisine güvenli şekilde erişebilmesi için
`/mcp` adresinde bir MCP sunucusu (Streamable HTTP) sunar. Araçlar MVC ve REST API ile **aynı servis katmanını**
çağırır; randevu kuralları ve sahiplik kontrolü yalnızca `Services/` içindedir.

### Yetkilendirme

1. Üye veya veteriner hesabıyla giriş yapın → sağ üstte adınız → **Profilim** → **MCP Erişim Anahtarı**.
2. Anahtara bir ad verip **Anahtar Oluştur**'a basın. Anahtar (`vk_...`) yalnızca bu an bir kez gösterilir;
   veritabanında yalnızca SHA-256 hash'i saklanır. Anahtar aynı sayfadan iptal edilebilir.
3. İstemci her istekte `Authorization: Bearer <ANAHTARINIZ>` başlığını gönderir. `McpToken` kimlik doğrulama
   şeması anahtarın hash'ini arar ve kullanıcıyı rolleriyle birlikte tanır. Anahtarsız, hatalı veya iptal edilmiş
   anahtarla gelen istek **401** alır. Site çerezi `/mcp` için geçerli değildir.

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

Örnek diyalog:

> **Kullanıcı:** Pamuk'un bir sonraki aşısı ne zaman?
>
> **Asistan** (`asi_takvimi` → `hayvanAdi: "Pamuk"`): Pamuk'un sıradaki aşısı 5'li Karma Aşı, 28.12.2026'da (20 gün sonra).
> Ayrıca İç Parazit dozu 28.11.2026'da yapılmalıydı, 10 gün gecikmiş.

### MCP Inspector ile test

1. Uygulamayı başlatın: `cd VetKlinik && dotnet run` (adres: `http://localhost:5104`).
2. Profilim sayfasından bir anahtar oluşturun ve kopyalayın.
3. Başka bir terminalde: `npx @modelcontextprotocol/inspector`
4. Açılan sayfada **Transport Type:** Streamable HTTP, **URL:** `http://localhost:5104/mcp`
5. **Authentication** bölümünde başlık adı `Authorization`, değeri `Bearer <ANAHTARINIZ>` → **Connect**.
6. **Tools → List Tools** → örneğin `asi_takvimi` seçin, `hayvanAdi` = `Pamuk` → **Run Tool**.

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
