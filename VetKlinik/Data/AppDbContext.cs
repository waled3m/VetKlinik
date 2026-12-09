using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulamanın veritabanı bağlamı (Code First).
// Her DbSet veritabanında bir tabloya karşılık gelir.
// IdentityDbContext<Kullanici> sayesinde kullanıcı, rol ve kullanıcı-rol tabloları
// (AspNetUsers, AspNetRoles, AspNetUserRoles ...) da bu veritabanında oluşturulur.
public class AppDbContext : IdentityDbContext<Kullanici>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---------- Çoka-çok ilişkiler ----------
        // EF Core ara tabloyu (join table) otomatik oluşturur; biz sadece adını veriyoruz.
        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.UzmanlikAlanlari)
            .WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        // ---------- Bire-çok ilişkiler ve silme davranışları ----------
        // Veteriner silinirse müsaitlik saatleri de silinir.
        modelBuilder.Entity<MusaitlikSaati>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.MusaitlikSaatleri)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan silinirse aşı kayıtları da silinir.
        modelBuilder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan silinirse randevuları da silinir.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan veteriner veya hizmet SİLİNEMEZ (geçmiş kayıtlar korunur).
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çakışma kontrolü sık sık "veterinerin o günkü randevuları" sorgusunu yapacak; index hızlandırır.
        modelBuilder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

        // Bir üyenin hayvanları sahip kimliği ile aranacak.
        modelBuilder.Entity<EvcilHayvan>()
            .HasIndex(e => e.SahipId);

        // ---------- Kullanıcı (Identity) ilişkileri ----------
        // Hayvanın sahibi bir kullanıcıdır. Kullanıcı silinirse hayvanları da silinir.
        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Veterinerin giriş hesabı (isteğe bağlı). Hesap silinirse veteriner kaydı kalır, bağlantı boşalır.
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // ---------- Başlangıç verileri (Seed) ----------
        modelBuilder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "VetKlinik Sakarya",
            Adres = "Serdivan, Sakarya",
            Telefon = "02640000000",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        modelBuilder.Entity<UzmanlikAlani>().HasData(
            new UzmanlikAlani { Id = 1, Ad = "Küçük Hayvan" },
            new UzmanlikAlani { Id = 2, Ad = "Egzotik Hayvan" },
            new UzmanlikAlani { Id = 3, Ad = "Cerrahi" },
            new UzmanlikAlani { Id = 4, Ad = "Dermatoloji" });

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 20, Ucret = 500m },
            new Hizmet { Id = 2, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 400m },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3500m },
            new Hizmet { Id = 4, Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1500m },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 750m });
    }
}
