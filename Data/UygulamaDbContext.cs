using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// Veritabanı ile konuşan ana sınıf.
// IdentityDbContext'ten türediği için kullanıcı ve rol tabloları otomatik oluşuyor.
public class UygulamaDbContext : IdentityDbContext<Kullanici>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Hekim> Hekimler => Set<Hekim>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> Hayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Durum veritabanında "Bekliyor" gibi yazı olarak durur, sayı olarak değil.
        modelBuilder.Entity<Randevu>()
            .Property(r => r.Durum)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        modelBuilder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        modelBuilder.Entity<EvcilHayvan>().Property(h => h.Kilo).HasPrecision(5, 2);

        // Randevusu olan hizmet, hekim veya hayvan silinmesin; ekranda gerekçe gösteriyoruz.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hayvan)
            .WithMany()
            .HasForeignKey(r => r.HayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hekim)
            .WithMany()
            .HasForeignKey(r => r.HekimId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Hekim>()
            .HasOne(h => h.Kullanici)
            .WithMany()
            .HasForeignKey(h => h.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany()
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        // Hayvan silinince aşıları, hekim silinince müsaitlik satırları da gitsin.
        modelBuilder.Entity<AsiKaydi>()
            .HasOne(a => a.Hayvan)
            .WithMany(h => h.Asilar)
            .HasForeignKey(a => a.HayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Musaitlik>()
            .HasOne(m => m.Hekim)
            .WithMany(h => h.Musaitlikler)
            .HasForeignKey(m => m.HekimId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bir hekimin aynı gün için iki müsaitlik satırı olmasın.
        modelBuilder.Entity<Musaitlik>()
            .HasIndex(m => new { m.HekimId, m.HaftaninGunu })
            .IsUnique();
    }
}
