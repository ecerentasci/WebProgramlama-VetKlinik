# Veteriner Kliniği Randevu Sistemi

Öğrenci: Ebrar Ceren Taşçı (g231210085)
Ders: Web Programlama - 2. Öğretim A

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
