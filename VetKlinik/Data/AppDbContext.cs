using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Entities;

namespace VetKlinik.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri { get; set; }
    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<UzmanlikAlani> UzmanlikAlanlari { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklar { get; set; }
    public DbSet<VeterinerHizmet> VeterinerHizmetler { get; set; }
    public DbSet<VeterinerMusaitlik> VeterinerMusaitliklar { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
    public DbSet<Randevu> Randevular { get; set; }
    public DbSet<MuayeneNotu> MuayeneNotlari { get; set; }
    public DbSet<McpErisimAnahtari> McpErisimAnahtarlari { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Klinik
        modelBuilder.Entity<Klinik>()
            .HasMany(k => k.CalismaSaatleri)
            .WithOne(c => c.Klinik)
            .HasForeignKey(c => c.KlinikId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Klinik>()
            .HasMany(k => k.Hizmetler)
            .WithOne(h => h.Klinik)
            .HasForeignKey(h => h.KlinikId)
            .OnDelete(DeleteBehavior.Cascade);

        // Veteriner
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.User)
            .WithMany()
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Klinik)
            .WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar)
            .WithOne(vu => vu.Veteriner)
            .HasForeignKey(vu => vu.VeterinererId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithOne(vh => vh.Veteriner)
            .HasForeignKey(vh => vh.VeterinererId)
            .OnDelete(DeleteBehavior.Cascade);

        // VeterinerUzmanlik (many-to-many)
        modelBuilder.Entity<VeterinerUzmanlik>()
            .HasKey(vu => new { vu.VeterinererId, vu.UzmanlikAlaniId });

        modelBuilder.Entity<VeterinerUzmanlik>()
            .HasOne(vu => vu.UzmanlikAlani)
            .WithMany(ua => ua.VeterinerUzmanliklar)
            .HasForeignKey(vu => vu.UzmanlikAlaniId)
            .OnDelete(DeleteBehavior.Cascade);

        // VeterinerHizmet (many-to-many)
        modelBuilder.Entity<VeterinerHizmet>()
            .HasKey(vh => new { vh.VeterinererId, vh.HizmetId });

        modelBuilder.Entity<VeterinerHizmet>()
            .HasOne(vh => vh.Hizmet)
            .WithMany(h => h.VeterinerHizmetler)
            .HasForeignKey(vh => vh.HizmetId)
            .OnDelete(DeleteBehavior.Cascade);

        // VeterinerMusaitlik
        modelBuilder.Entity<VeterinerMusaitlik>()
            .HasOne(vm => vm.Veteriner)
            .WithMany(v => v.Musaitliklar)
            .HasForeignKey(vm => vm.VeterinererId)
            .OnDelete(DeleteBehavior.Cascade);

        // EvcilHayvan
        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(eh => eh.Sahip)
            .WithMany()
            .HasForeignKey(eh => eh.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // AsiKaydi
        modelBuilder.Entity<AsiKaydi>()
            .HasOne(ak => ak.EvcilHayvan)
            .WithMany(eh => eh.AsiKayitlari)
            .HasForeignKey(ak => ak.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevu
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(eh => eh.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinererId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.MuayeneNotu)
            .WithOne(mn => mn.Randevu)
            .HasForeignKey<MuayeneNotu>(mn => mn.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index'ler
        modelBuilder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinererId, r.BaslangicZamani });

        modelBuilder.Entity<VeterinerMusaitlik>()
            .HasIndex(vm => new { vm.VeterinererId, vm.Gun });

        // MuayeneNotu
        modelBuilder.Entity<MuayeneNotu>()
            .HasOne(mn => mn.Veteriner)
            .WithMany(v => v.MuayeneNotlari)
            .HasForeignKey(mn => mn.VeterinererId)
            .OnDelete(DeleteBehavior.Restrict);

        // McpErisimAnahtari
        modelBuilder.Entity<McpErisimAnahtari>()
            .HasOne(ma => ma.User)
            .WithMany()
            .HasForeignKey(ma => ma.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<McpErisimAnahtari>()
            .HasIndex(ma => ma.Hash)
            .IsUnique();

        // Decimal hassasiyeti
        modelBuilder.Entity<Hizmet>()
            .Property(h => h.Ucret)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Randevu>()
            .Property(r => r.Ucret)
            .HasPrecision(10, 2);

        modelBuilder.Entity<EvcilHayvan>()
            .Property(eh => eh.Kilo)
            .HasPrecision(5, 2);

        modelBuilder.Entity<MuayeneNotu>()
            .Property(mn => mn.KiloOlcumu)
            .HasPrecision(5, 2);
    }
}
