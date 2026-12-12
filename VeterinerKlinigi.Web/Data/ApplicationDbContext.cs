using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();

    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri
        => Set<KlinikCalismaSaati>();

    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();

    public DbSet<VeterinerMusaitligi> VeterinerMusaitlikleri
        => Set<VeterinerMusaitligi>();

    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();

    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();

    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany()
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany()
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasIndex(r => new
            {
                r.VeterinerId,
                r.BaslangicZamani
            });
    }
}