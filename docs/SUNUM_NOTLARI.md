# Sunum Notları — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Ebrar Ceren Taşçı — g231210085 — Grup 2A

## Önerilen demo akışı (~10 dk)

1. **Ana sayfa:** Hizmet ve hekim kartları veritabanından geliyor.
2. **Admin** (`g231210085@sakarya.edu.tr` / `sau`):
   - Dashboard ve ciro grafiği.
   - Veteriner detayı: uzmanlık, hizmet ve müsaitlik.
   - Klinik çalışma saatleri.
3. **Üye** (`uye1@clinic.com`):
   - Hayvanlarım → Pamuk → aşı takvimi (yaklaşan ve gecikmiş).
   - Randevu sihirbazı → uygun saatler (AJAX).
   - Dolu saati deneyip çakışma mesajını gösterme.
4. **Veteriner** (`vet1@clinic.com`):
   - Bekleyen randevuyu onayla, başka birini nedenle reddet.
   - Tamamlanan randevuya muayene notu yaz.
5. **IDOR:** `uye2` ile Zeynep'in hayvanının adresini (`/EvcilHayvan/Detay/1`) aç → 404.
6. **Swagger:**
   - `GET /api/uygunluk`.
   - `POST /api/randevular` → 201, aynısı → 409.
7. **MCP Inspector:**
   - Profilim → anahtar oluştur.
   - `asi_takvimi` ve `randevu_olustur` araçlarını çalıştır.
8. **Testler:** `dotnet test` → 44 test geçti.

---

## Modüller

### 1. Kimlik ve roller
- **Dosyalar:**
  - `Controllers/AccountController.cs`
  - `Data/AppUser.cs`
  - `Data/SeedData.cs`
  - `Program.cs` (Identity ayarları)
- **Nasıl çalışır:**
  - ASP.NET Core Identity kullanılıyor; 3 rol var: Admin, Veteriner, Uye.
  - Kayıt olan herkes `Uye` rolü alır; rol formdan seçilemez.
  - Admin ve veteriner hesapları seed ile oluşturulur.
  - Giriş sonrası `returnUrl`, `Url.IsLocalUrl` ile kontrol edilir (açık yönlendirme koruması).
- **Hoca sorusu:** *Şifre "sau" nasıl kabul ediliyor, Identity en az 6 karakter istemiyor mu?*
  - Ödev bu şifreyi istediği için `Program.cs`'te parola kuralları gevşetildi (`RequiredLength = 3` vb.).
  - Gerçek bir sistemde bu ayarlar sıkılaştırılmalı.

### 2. Klinik, hizmet, uzmanlık, veteriner (Admin CRUD)
- **Dosyalar:**
  - `Areas/Admin/Controllers/*`
  - `Services/KlinikService.cs`
  - `Services/HizmetService.cs`
  - `Services/VeterinerService.cs`
  - `Services/VeterinerMusaitlikService.cs`
- **Nasıl çalışır:**
  - Admin alanı `[Area("Admin")]` ve `[Authorize(Roles = "Admin")]` ile korunur.
  - Hizmetin **süresi** randevunun bitiş saatini, **ücreti** randevu ücretini belirler.
  - Veterinerin hangi hizmetleri verebildiği `VeterinerHizmet` ara tablosunda tutulur.
  - Haftalık çalışma aralıkları `VeterinerMusaitlik` tablosundadır.
- **Hoca sorusu:** *Randevusu olan bir hizmeti silersem ne olur?*
  - İlişki `DeleteBehavior.Restrict` olduğu için silinmez ve kullanıcıya Türkçe uyarı gösterilir.
  - Hizmetin silinmek yerine pasif yapılması önerilir (`Aktif = false`).

### 3. Evcil hayvan ve aşı takibi
- **Dosyalar:**
  - `Services/EvcilHayvanService.cs`
  - `Services/AsiKaydiService.cs`
  - `Services/AsiTakvimi.cs`
  - `Services/FotografService.cs`
  - `Controllers/EvcilHayvanController.cs`
- **Nasıl çalışır:**
  - Bütün sorgular `SahipId == giriş yapan kullanıcı` filtresiyle yapılır.
  - Aşı kaydının sonraki doz tarihine göre üç durum hesaplanır:
    - yaklaşan (30 gün içinde),
    - gecikmiş (tarihi geçmiş),
    - sıradaki.
  - Fotoğrafta uzantı, içerik tipi, dosya imzası (ilk baytlar) ve boyut (2 MB) kontrol edilir.
  - Dosya adı GUID olarak yeniden verilir.
- **Hoca sorusu:** *Başka birinin hayvanının Id'sini adres çubuğuna yazarsam?*
  - Servis o kaydı bulamaz (sorguda sahip filtresi var), sonuç 404 olur.
  - 403 yerine 404 dönülür, böylece kaydın var olduğu bile sızmaz.

### 4. Randevu ve çakışma kontrolü (projenin kalbi)
- **Dosyalar:**
  - `Services/UygunlukService.cs` (zaman kuralları, uygun saatler)
  - `Services/RandevuService.cs` (oluşturma, durum, yetki)
  - `Services/RandevuDurumMakinesi.cs`
  - `wwwroot/js/randevu-sihirbazi.js`
- **Sırayla yapılan kontroller:**
  1. Hekim bu hizmeti veriyor mu?
  2. Başlangıç geçmişte mi?
  3. Klinik o gün açık mı ve saat aralığı çalışma saatleri içinde mi?
  4. Aralık hekimin müsaitlik aralıklarından birine sığıyor mu?
  5. Hekimin aktif bir randevusuyla çakışıyor mu?
  6. Aynı hayvanın aynı saatte başka randevusu var mı?
- **Çakışma formülü:** `aBas < bBit && aBit > bBas`.
- **Uygun saatler:** 15 dakikalık adımlarla taranır; hizmet süresinin tamamı boş olmalıdır.
- **Hoca sorusu:** *İki kişi aynı anda aynı saate randevu alırsa?*
  - Kontrol ve kayıt aynı transaction içinde yapılıyor.
  - SQLite yazma kilidi yüzünden ikinci istek bekler, sonra çakışmayı görür ve reddedilir.
- **Hoca sorusu:** *60 dakikalık bir işlem 10:00'a alınırsa 10:30 dolu görünür mü?*
  - Evet. Bitiş, başlangıç + süre olarak hesaplanır ve aralık kesişimine bakılır.
- **Hoca sorusu:** *Durumlar nasıl değişiyor?*
  - `RandevuDurumMakinesi`'nde izin verilen geçişler tablo olarak tanımlı.
  - Örnek akış: Bekliyor → Onaylandı → Tamamlandı. Reddederken neden zorunludur.
  - Başka hekim, randevuyu onaylayamaz (servis kontrol eder).

### 5. Veteriner paneli ve muayene notu
- **Dosyalar:**
  - `Controllers/VeterinerPanelController.cs`
  - `Views/VeterinerPanel/*`
- **Nasıl çalışır:**
  - Hekim yalnızca kendisine alınan randevuları görür.
  - Muayene notu yalnızca *Tamamlandı* randevuya ve yalnızca o randevunun hekimi tarafından yazılır.
  - Ölçülen kilo yazılırsa hayvanın kilosu da güncellenir.

### 6. REST API
- **Dosyalar:**
  - `Controllers/Api/*`
  - `Dtos/*`
  - `VetKlinik.http`
  - `Program.cs` (Swagger, ProblemDetails)
- **Nasıl çalışır:**
  - Entity yerine DTO döner; döngüsel referans ve gizli alan sızıntısı olmaz.
  - `ServiceResult` içindeki hata türü HTTP koduna çevrilir: 400, 404, 409.
  - Oturum yoksa yönlendirme yerine 401, rol yetmiyorsa 403 döner.
- **Hoca sorusu:** *Neden entity'yi doğrudan döndürmediniz?*
  - Navigation property'ler döngü oluşturur.
  - Identity kullanıcısının hash gibi alanları sızabilir.
  - API sözleşmesi veritabanı şemasına bağlı kalır.
- **Hoca sorusu:** *API'de CSRF nasıl önleniyor?*
  - Yalnızca `application/json` kabul ediliyor; başka site formla JSON gönderemez (415).
  - Çerez `SameSite=Lax`.

### 7. LINQ raporu
- **Dosyalar:**
  - `Services/RaporService.cs`
  - `Controllers/Api/RaporlarController.cs`
  - `wwwroot/js/hizmet-raporu.js`
- **Nasıl çalışır:**
  - `GroupBy(HizmetId)` ile gruplanır; `Count` ve koşullu `Sum(Ucret)` hesaplanır.
  - Ciroya yalnızca Onaylandı ve Tamamlandı randevular girer.
  - Grafik jQuery AJAX ve Chart.js ile çizilir.
- **Hoca sorusu:** *Hizmet fiyatı değişirse eski ciro bozulur mu?*
  - Bozulmaz; ücret randevu oluşturulurken `Randevu.Ucret` alanına kopyalanıyor.

### 8. MCP sunucusu
- **Dosyalar:**
  - `Mcp/VetKlinikAraclari.cs`
  - `Mcp/McpTokenAuthenticationHandler.cs`
  - `Services/McpAnahtarService.cs`
  - `Controllers/ProfilController.cs`
- **Nasıl çalışır:**
  - `/mcp` adresinde 7 araç sunulur.
  - Kullanıcı Profilim sayfasından anahtar üretir; veritabanına yalnızca SHA-256 hash'i yazılır.
  - İstemci `Authorization: Bearer` başlığı gönderir; handler hash'i bulur ve kullanıcıyı rolleriyle tanır.
  - Araçlar MVC ile aynı servisleri çağırır.
- **Hoca sorusu:** *MCP nedir, neden eklendi?*
  - Asistan uygulamalarının araç çağırmasını standartlaştıran bir protokoldür.
  - Kullanıcı "Pamuk'un aşısı ne zaman?" diye sorduğunda asistan `asi_takvimi` aracını çağırır.
- **Hoca sorusu:** *Anahtar çalınırsa?*
  - Kullanıcı Profilim sayfasından iptal eder.
  - Anahtar yalnızca o kullanıcının verisine erişebilir.
  - Veritabanı sızsa bile düz anahtar orada değildir.

### 9. Testler
- **Dosyalar:** `VetKlinik.Tests/*`
- **Nasıl çalışır:**
  - SQLite in-memory veritabanı ve sabit saat (`TimeProvider`) kullanılır; sonuçlar güne göre değişmez.
  - 44 test çalışır. Kapsamı:
    - çakışma ve müsaitlik,
    - durum geçişleri,
    - sahiplik,
    - MCP.

### 10. Güvenlik özeti
- IDOR koruması servis katmanında.
- `[ValidateAntiForgeryToken]` bütün POST'larda.
- Doğrulama hem istemcide hem sunucuda. Ondalık sayıda virgül girilirse hata verilir.
- Dosya imzası kontrolü.
- Açık yönlendirme koruması.
- Güvenlik başlıkları.
- Production'da hata ayrıntısı gösterilmez ve Swagger kapalıdır.
- Gizli bilgi depoda yok; gerekirse user-secrets kullanılır.
