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
                Telefon = "0532 000 0000",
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
                Telefon = "0264 XXX XXXX",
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
                ("vet1@clinic.com", "Dr. Ahmet", "Yılmaz", "0532 111 1111"),
                ("vet2@clinic.com", "Dr. Ayşe", "Kaya", "0532 222 2222"),
                ("vet3@clinic.com", "Dr. Mehmet", "Demir", "0532 333 3333")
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

            // Veteriner - Hizmet ilişkileri
            foreach (var vet in veterinerler)
            {
                foreach (var hizmet in hizmetler)
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinererId = vet.Id,
                        HizmetId = hizmet.Id
                    });
                }
            }

            await context.SaveChangesAsync();

            // Üye kullanıcıları ve evcil hayvanları
            var uyeKullanicilar = new[]
            {
                ("uye1@clinic.com", "Zeynep", "Çelik", "0532 444 4444"),
                ("uye2@clinic.com", "Emre", "Sözer", "0532 555 5555")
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
                        Cinsiyet = Cinsiyet.Dişi,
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
                        Cinsiyet = ad == "Zeynep" ? Cinsiyet.Erkek : Cinsiyet.Dişi,
                        OlusturulmaTarihi = DateTime.Now
                    }
                };
                context.EvcilHayvanlar.AddRange(hayvanlar);
                await context.SaveChangesAsync();

                // Her hayvan için aşı kayıtları
                foreach (var hayvan in hayvanlar)
                {
                    context.AsiKayitlari.Add(new AsiKaydi
                    {
                        EvcilHayvanId = hayvan.Id,
                        AsiAdi = "5\'li Aşı",
                        YapildigiTarih = new DateTime(2024, 11, 1),
                        SonrakiDozTarihi = new DateTime(2025, 11, 1),
                        Not = "Rutin aşılama"
                    });

                    context.AsiKayitlari.Add(new AsiKaydi
                    {
                        EvcilHayvanId = hayvan.Id,
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = new DateTime(2024, 10, 15),
                        SonrakiDozTarihi = new DateTime(2027, 10, 15),
                        Not = "Kuduz aşısı"
                    });
                }
            }

            // Örnek randevular
            var uyeEmre = await userManager.FindByEmailAsync("uye2@clinic.com");
            if (uyeEmre != null)
            {
                var emreHayvan = context.EvcilHayvanlar.First(eh => eh.SahipId == uyeEmre.Id && eh.Ad == "Sarı");
                var muayeneHizmeti = context.Hizmetler.First(h => h.Ad == "Muayene");
                var veteriner = context.Veterinerler.First();

                context.Randevular.Add(new Randevu
                {
                    EvcilHayvanId = emreHayvan.Id,
                    VeterinererId = veteriner.Id,
                    HizmetId = muayeneHizmeti.Id,
                    BaslangicZamani = DateTime.Now.AddDays(2).Date.AddHours(10),
                    BitisZamani = DateTime.Now.AddDays(2).Date.AddHours(10).AddMinutes(15),
                    Ucret = muayeneHizmeti.Ucret,
                    Durum = RandevuDurumu.Bekliyor,
                    OlusturulmaTarihi = DateTime.Now
                });

                context.Randevular.Add(new Randevu
                {
                    EvcilHayvanId = emreHayvan.Id,
                    VeterinererId = veteriner.Id,
                    HizmetId = context.Hizmetler.First(h => h.Ad == "Aşılama").Id,
                    BaslangicZamani = DateTime.Now.AddDays(5).Date.AddHours(14),
                    BitisZamani = DateTime.Now.AddDays(5).Date.AddHours(14).AddMinutes(15),
                    Ucret = 200,
                    Durum = RandevuDurumu.Onaylandı,
                    OlusturulmaTarihi = DateTime.Now
                });
            }

            await context.SaveChangesAsync();
        }
    }
}
