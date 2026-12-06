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
