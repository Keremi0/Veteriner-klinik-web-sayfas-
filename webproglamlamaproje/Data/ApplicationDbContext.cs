using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Models;

namespace webproglamlamaproje.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Klinik> Klinikler { get; set; }

        public DbSet<Hizmet> Hizmetler { get; set; }

        public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri
        { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Aynı klinik ve gün için tek kayıt
            builder.Entity<KlinikCalismaSaati>()
                .HasIndex(x => new { x.KlinikId, x.Gun })
                .IsUnique();

            // Klinik - Hizmet ilişkisi
            builder.Entity<Hizmet>()
                .HasOne(h => h.Klinik)
                .WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            // Klinik - Çalışma saatleri ilişkisi
            builder.Entity<KlinikCalismaSaati>()
                .HasOne(c => c.Klinik)
                .WithMany(k => k.CalismaSaatleri)
                .HasForeignKey(c => c.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
