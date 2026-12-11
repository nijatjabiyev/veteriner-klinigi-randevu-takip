using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();

    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitligi> VeterinerMusaitlikleri => Set<VeterinerMusaitligi>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
}