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

    // Diğer tablolar (Klinik, Hizmet, Randevu ...) 4 Aralık'ta buraya DbSet olarak eklenecek.

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının ayarları için önce temel sınıfın metodu çağrılmalı.
        base.OnModelCreating(builder);

        // İki kullanıcı aynı MCP anahtarına sahip olamaz.
        // Anahtarı olmayan (null) kullanıcılar bu kurala takılmaz.
        builder.Entity<Kullanici>()
            .HasIndex(k => k.McpAnahtari)
            .IsUnique();
    }
}
