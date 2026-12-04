using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// Veritabanıyla konuşan sınıf.
// IdentityDbContext<Kullanici> sayesinde kullanıcı, rol ve giriş tabloları
// (AspNetUsers, AspNetRoles ...) bizim tablolarımızla aynı veritabanında oluşur.
public class ApplicationDbContext : IdentityDbContext<Kullanici>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Her DbSet veritabanında bir tabloya karşılık gelir.
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklari => Set<VeterinerUzmanlik>();
    public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının ayarları için önce temel sınıfın metodu çağrılmalı.
        base.OnModelCreating(builder);

        // İki kullanıcı aynı MCP anahtarına sahip olamaz.
        // Anahtarı olmayan (null) kullanıcılar bu kurala takılmaz.
        builder.Entity<Kullanici>()
            .HasIndex(k => k.McpAnahtari)
            .IsUnique();

        // Çoka çok ara tablolarında birincil anahtar iki alanın birleşimidir.
        // Böylece aynı veteriner-uzmanlık çifti iki kez eklenemez.
        builder.Entity<VeterinerUzmanlik>()
            .HasKey(vu => new { vu.VeterinerId, vu.UzmanlikId });

        builder.Entity<VeterinerHizmet>()
            .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

        // Randevusu olan hizmet, veteriner veya hayvan silinemez (Restrict).
        // EF'in varsayılanı Cascade olsaydı, örneğin bir hizmet silinince eski randevular da
        // silinir ve ciro raporu bozulurdu. Servis bu durumda kullanıcıya hata mesajı gösterir.
        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        // Hayvan silinince aşı kayıtları da silinir (Cascade).
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(h => h.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevu ile muayene notu bire birdir: bir randevunun en fazla bir notu olur.
        // Randevu silinirse notu da silinir.
        builder.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu)
            .WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MuayeneNotu>()
            .HasIndex(m => m.RandevuId)
            .IsUnique();

        // Bir veteriner hesabı yalnızca bir veteriner kaydına bağlanabilir.
        // Hesap silinirse veteriner kaydı kalır, bağlantısı boşaltılır (SetNull).
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Veteriner>()
            .HasIndex(v => v.KullaniciId)
            .IsUnique();

        // Hayvanın sahibi (Kullanici) ile ilişki.
        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany()
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
