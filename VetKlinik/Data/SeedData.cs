using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Entities;

namespace VetKlinik.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<AppDbContext>();
        var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Roller oluştur
        string[] roles = { "Admin", "Veteriner", "Uye" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Admin kullanıcısı
        var adminEmail = "g231210085@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                Ad = "Admin",
                Soyad = "Kullanıcı",
                Telefon = "0532 000 00 00",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // Klinik
        if (!context.Klinikler.Any())
        {
            var klinik = new Klinik
            {
                Ad = "Merkez Veteriner Kliniği",
                Adres = "Sakarya, Türkiye",
                Telefon = "0264 295 00 00",
                Email = "info@vetklinik.com",
                Aktif = true
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();

            // Çalışma saatleri
            for (int i = 1; i <= 5; i++)
            {
                context.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
                {
                    KlinikId = klinik.Id,
                    Gun = (DayOfWeek)i,
                    AciliseSaati = new TimeOnly(9, 0),
                    KapanisSaati = new TimeOnly(18, 0),
                    Kapali = false
                });
            }

            // Hizmetler
            var hizmetler = new[]
            {
                new Hizmet { KlinikId = klinik.Id, Ad = "Muayene", Aciklama = "Rutin ve acil muayene", SureDakika = 15, Ucret = 150 },
                new Hizmet { KlinikId = klinik.Id, Ad = "Aşılama", Aciklama = "Koruyucu aşılar", SureDakika = 15, Ucret = 200 },
                new Hizmet { KlinikId = klinik.Id, Ad = "Kısırlaştırma", Aciklama = "Cerrahi kısırlaştırma", SureDakika = 60, Ucret = 1500 },
                new Hizmet { KlinikId = klinik.Id, Ad = "Diş Temizliği", Aciklama = "Profesyonel diş bakımı", SureDakika = 45, Ucret = 800 },
                new Hizmet { KlinikId = klinik.Id, Ad = "Tıraş ve Bakım", Aciklama = "Tırnak kesimi ve cilt bakımı", SureDakika = 30, Ucret = 300 }
            };
            context.Hizmetler.AddRange(hizmetler);

            // Uzmanlık alanları
            var uzmanliklar = new[]
            {
                new UzmanlikAlani { Ad = "Küçük Hayvan" },
                new UzmanlikAlani { Ad = "Cerrahi" },
                new UzmanlikAlani { Ad = "Dermatoloji" },
                new UzmanlikAlani { Ad = "Kardiyoloji" }
            };
            context.UzmanlikAlanlari.AddRange(uzmanliklar);
            await context.SaveChangesAsync();

            // Veteriner kullanıcıları ve hekim profilleri
            var veterinerKullanicilar = new[]
            {
                ("vet1@clinic.com", "Ahmet", "Yılmaz", "0532 111 11 11"),
                ("vet2@clinic.com", "Ayşe", "Kaya", "0532 222 22 22"),
                ("vet3@clinic.com", "Mehmet", "Demir", "0532 333 33 33")
            };

            var veterinerler = new List<Veteriner>();
            foreach (var (email, ad, soyad, telefon) in veterinerKullanicilar)
            {
                var vetUser = await userManager.FindByEmailAsync(email);
                if (vetUser == null)
                {
                    vetUser = new AppUser
                    {
                        UserName = email,
                        Email = email,
                        Ad = ad,
                        Soyad = soyad,
                        Telefon = telefon,
                        EmailConfirmed = true
                    };
                    await userManager.CreateAsync(vetUser, "sau");
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
                }

                var veteriner = new Veteriner
                {
                    UserId = vetUser.Id,
                    KlinikId = klinik.Id,
                    Ad = ad,
                    Soyad = soyad,
                    Unvan = "Dr.",
                    Telefon = telefon,
                    Biyografi = "Uzman veteriner hekim"
                };
                veterinerler.Add(veteriner);
            }
            context.Veterinerler.AddRange(veterinerler);
            // Hekim Id'leri müsaitlik ve hizmet kayıtlarında kullanılacağı için önce kaydedilir
            await context.SaveChangesAsync();

            // Veteriner müsaitlikleri (Pazartesi-Cuma, 09:00-17:00)
            foreach (var vet in veterinerler)
            {
                for (int i = 1; i <= 5; i++)
                {
                    context.VeterinerMusaitliklar.Add(new VeterinerMusaitlik
                    {
                        VeterinererId = vet.Id,
                        Gun = (DayOfWeek)i,
                        BaslangicSaati = new TimeOnly(9, 0),
                        BitisSaati = new TimeOnly(17, 0)
                    });
                }
            }

            // Veteriner - Hizmet ilişkileri: her hekim her hizmeti vermez (API'de ?hizmetId= filtresi anlamlı olsun)
            //   Ahmet  → hepsi
            //   Ayşe   → kısırlaştırma hariç
            //   Mehmet → muayene, aşılama, tıraş ve bakım
            var hekimHizmetleri = new[]
            {
                hizmetler.Select(h => h.Ad).ToArray(),
                hizmetler.Select(h => h.Ad).Where(a => a != "Kısırlaştırma").ToArray(),
                new[] { "Muayene", "Aşılama", "Tıraş ve Bakım" }
            };
            for (int i = 0; i < veterinerler.Count; i++)
            {
                foreach (var hizmet in hizmetler.Where(h => hekimHizmetleri[i].Contains(h.Ad)))
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinererId = veterinerler[i].Id,
                        HizmetId = hizmet.Id
                    });
                }
            }

            // Veteriner - Uzmanlık ilişkileri (API'de ?uzmanlik= filtresi)
            var hekimUzmanliklari = new[]
            {
                new[] { "Küçük Hayvan", "Cerrahi" },
                new[] { "Küçük Hayvan", "Dermatoloji" },
                new[] { "Kardiyoloji" }
            };
            for (int i = 0; i < veterinerler.Count; i++)
            {
                foreach (var uzmanlik in uzmanliklar.Where(u => hekimUzmanliklari[i].Contains(u.Ad)))
                {
                    context.VeterinerUzmanliklar.Add(new VeterinerUzmanlik
                    {
                        VeterinererId = veterinerler[i].Id,
                        UzmanlikAlaniId = uzmanlik.Id
                    });
                }
            }

            await context.SaveChangesAsync();

            // Üye kullanıcıları ve evcil hayvanları
            var uyeKullanicilar = new[]
            {
                ("uye1@clinic.com", "Zeynep", "Çelik", "0532 444 44 44"),
                ("uye2@clinic.com", "Emre", "Sözer", "0532 555 55 55")
            };

            foreach (var (email, ad, soyad, telefon) in uyeKullanicilar)
            {
                var uyeUser = await userManager.FindByEmailAsync(email);
                if (uyeUser == null)
                {
                    uyeUser = new AppUser
                    {
                        UserName = email,
                        Email = email,
                        Ad = ad,
                        Soyad = soyad,
                        Telefon = telefon,
                        EmailConfirmed = true
                    };
                    await userManager.CreateAsync(uyeUser, "sau");
                    await userManager.AddToRoleAsync(uyeUser, "Uye");
                }

                // Her üyeye 2 evcil hayvan
                var hayvanlar = new[]
                {
                    new EvcilHayvan
                    {
                        SahipId = uyeUser.Id,
                        Ad = "Pamuk",
                        Tur = "Köpek",
                        Irk = "Poodle",
                        DogumTarihi = new DateTime(2022, 3, 15),
                        Kilo = 8.5m,
                        Cinsiyet = Cinsiyet.Disi,
                        OlusturulmaTarihi = DateTime.Now
                    },
                    new EvcilHayvan
                    {
                        SahipId = uyeUser.Id,
                        Ad = ad == "Zeynep" ? "Mavi" : "Sarı",
                        Tur = "Kedi",
                        Irk = "Tekir",
                        DogumTarihi = new DateTime(2021, 7, 20),
                        Kilo = 4.2m,
                        Cinsiyet = ad == "Zeynep" ? Cinsiyet.Erkek : Cinsiyet.Disi,
                        OlusturulmaTarihi = DateTime.Now
                    }
                };
                context.EvcilHayvanlar.AddRange(hayvanlar);
                await context.SaveChangesAsync();

                // Her hayvan için aşı kayıtları. Tarihler bugüne göre hesaplanır ki demoda
                // her zaman bir yaklaşan, bir gecikmiş ve bir ileri tarihli aşı görünsün.
                var bugun = DateTime.Today;
                foreach (var hayvan in hayvanlar)
                {
                    context.AsiKayitlari.Add(new AsiKaydi
                    {
                        EvcilHayvanId = hayvan.Id,
                        AsiAdi = "5'li Karma Aşı",
                        YapildigiTarih = bugun.AddMonths(-11),
                        SonrakiDozTarihi = bugun.AddDays(20), // yaklaşıyor
                        Not = "Yıllık rapel",
                        OlusturulmaTarihi = DateTime.Now
                    });

                    context.AsiKayitlari.Add(new AsiKaydi
                    {
                        EvcilHayvanId = hayvan.Id,
                        AsiAdi = "İç Parazit",
                        YapildigiTarih = bugun.AddMonths(-4),
                        SonrakiDozTarihi = bugun.AddDays(-10), // gecikmiş
                        Not = "3 ayda bir",
                        OlusturulmaTarihi = DateTime.Now
                    });

                    context.AsiKayitlari.Add(new AsiKaydi
                    {
                        EvcilHayvanId = hayvan.Id,
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = bugun.AddMonths(-2),
                        SonrakiDozTarihi = bugun.AddMonths(10), // planlandı
                        Not = "Zorunlu aşı",
                        OlusturulmaTarihi = DateTime.Now
                    });
                }
            }

            // Örnek randevular — tarihler bugüne göre hesaplanır, hafta sonuna denk gelenler kaydırılır.
            // Demoda her durumdan randevu olsun: bekleyen, onaylı, geçmiş onaylı (tamamlanabilir),
            // tamamlanmış (muayene notlu) ve reddedilmiş.
            var bugunTarih = DateTime.Today;
            var hizmetMuayene = context.Hizmetler.First(h => h.Ad == "Muayene");
            var hizmetAsilama = context.Hizmetler.First(h => h.Ad == "Aşılama");
            var hizmetDis = context.Hizmetler.First(h => h.Ad == "Diş Temizliği");
            var hizmetKisirlastirma = context.Hizmetler.First(h => h.Ad == "Kısırlaştırma");
            var hizmetTiras = context.Hizmetler.First(h => h.Ad == "Tıraş ve Bakım");
            var vetAhmet = veterinerler[0];
            var vetAyse = veterinerler[1];
            var vetMehmet = veterinerler[2];

            var uyeZeynep = await userManager.FindByEmailAsync("uye1@clinic.com");
            var uyeEmre = await userManager.FindByEmailAsync("uye2@clinic.com");
            var pamuk = context.EvcilHayvanlar.First(h => h.SahipId == uyeZeynep!.Id && h.Ad == "Pamuk");
            var mavi = context.EvcilHayvanlar.First(h => h.SahipId == uyeZeynep!.Id && h.Ad == "Mavi");
            var sari = context.EvcilHayvanlar.First(h => h.SahipId == uyeEmre!.Id && h.Ad == "Sarı");

            Randevu YeniRandevu(EvcilHayvan hayvan, Veteriner vet, Hizmet hizmet, DateTime baslangic, RandevuDurumu durum) => new()
            {
                EvcilHayvanId = hayvan.Id,
                VeterinererId = vet.Id,
                HizmetId = hizmet.Id,
                BaslangicZamani = baslangic,
                BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
                Ucret = hizmet.Ucret,
                Durum = durum,
                OlusturulmaTarihi = DateTime.Now
            };

            var tamamlanan = YeniRandevu(pamuk, vetAyse, hizmetMuayene, IsGunu(bugunTarih.AddDays(-14), -1).AddHours(11), RandevuDurumu.Tamamlandi);
            tamamlanan.MuayeneNotu = new MuayeneNotu
            {
                VeterinererId = vetAyse.Id,
                Teshis = "Hafif kulak enfeksiyonu",
                Bulgular = "Sağ kulakta kızarıklık ve kaşıntı.",
                Tedavi = "Kulak temizliği yapıldı.",
                ReceteVeOneri = "Kulak damlası, günde 2 kez, 7 gün.",
                KiloOlcumu = 8.5m,
                OlusturulmaTarihi = DateTime.Now
            };

            var reddedilen = YeniRandevu(mavi, vetAyse, hizmetMuayene, IsGunu(bugunTarih.AddDays(4), 1).AddHours(9), RandevuDurumu.Reddedildi);
            reddedilen.RedNedeni = "Hekim o gün kongrede, lütfen başka bir gün seçin.";

            context.Randevular.AddRange(
                tamamlanan,
                reddedilen,
                YeniRandevu(pamuk, vetAhmet, hizmetMuayene, IsGunu(bugunTarih.AddDays(-1), -1).AddHours(15), RandevuDurumu.Onaylandi),
                YeniRandevu(mavi, vetAhmet, hizmetDis, IsGunu(bugunTarih.AddDays(3), 1).AddHours(11), RandevuDurumu.Bekliyor),
                YeniRandevu(sari, vetAhmet, hizmetMuayene, IsGunu(bugunTarih.AddDays(2), 1).AddHours(10), RandevuDurumu.Bekliyor),
                YeniRandevu(sari, vetAhmet, hizmetAsilama, IsGunu(bugunTarih.AddDays(5), 1).AddHours(14), RandevuDurumu.Onaylandi),
                // Geçmişte tamamlanmış randevular: hizmet raporunda (ciro grafiği) birden çok hizmet görünsün
                YeniRandevu(sari, vetAhmet, hizmetKisirlastirma, IsGunu(bugunTarih.AddDays(-21), -1).AddHours(10), RandevuDurumu.Tamamlandi),
                YeniRandevu(pamuk, vetAyse, hizmetDis, IsGunu(bugunTarih.AddDays(-28), -1).AddHours(13), RandevuDurumu.Tamamlandi),
                YeniRandevu(mavi, vetMehmet, hizmetTiras, IsGunu(bugunTarih.AddDays(-7), -1).AddHours(16), RandevuDurumu.Tamamlandi));

            await context.SaveChangesAsync();
        }
    }

    // Hafta sonuna denk gelen tarihi en yakın iş gününe kaydırır (yon: 1 ileri, -1 geri)
    private static DateTime IsGunu(DateTime tarih, int yon)
    {
        while (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            tarih = tarih.AddDays(yon);
        return tarih.Date;
    }
}
