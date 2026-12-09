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

        public DbSet<Veteriner> Veterinerler { get; set; }

        public DbSet<VeterinerHizmet> VeterinerHizmetleri { get; set; }

        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri { get; set; }

        public DbSet<HayvanSahibi> HayvanSahipleri { get; set; }

        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }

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


            // Veteriner - Identity kullanıcı ilişkisi
            builder.Entity<Veteriner>()
                .HasOne(v => v.User)
                .WithOne()
                .HasForeignKey<Veteriner>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Veteriner - Klinik ilişkisi
            builder.Entity<Veteriner>()
                .HasOne(v => v.Klinik)
                .WithMany()
                .HasForeignKey(v => v.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            // VeterinerHizmet birleşik birincil anahtarı
            builder.Entity<VeterinerHizmet>()
                .HasKey(vh => new
                {
                    vh.VeterinerId,
                    vh.HizmetId
                });

            // Veteriner - VeterinerHizmet ilişkisi
            builder.Entity<VeterinerHizmet>()
                .HasOne(vh => vh.Veteriner)
                .WithMany(v => v.VeterinerHizmetleri)
                .HasForeignKey(vh => vh.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Hizmet - VeterinerHizmet ilişkisi
            builder.Entity<VeterinerHizmet>()
                .HasOne(vh => vh.Hizmet)
                .WithMany()
                .HasForeignKey(vh => vh.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Veteriner - Müsaitlik ilişkisi
            builder.Entity<VeterinerMusaitlik>()
                .HasOne(vm => vm.Veteriner)
                .WithMany(v => v.Musaitlikler)
                .HasForeignKey(vm => vm.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Aynı veterinere aynı gün için tek kayıt
            builder.Entity<VeterinerMusaitlik>()
                .HasIndex(vm => new
                {
                    vm.VeterinerId,
                    vm.Gun
                })
                .IsUnique();


            // Hayvan sahibi - Identity kullanıcı ilişkisi
            builder.Entity<HayvanSahibi>()
                .HasOne(h => h.User)
                .WithOne()
                .HasForeignKey<HayvanSahibi>(h => h.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Her kullanıcı yalnızca bir profil oluşturabilir
            builder.Entity<HayvanSahibi>()
                .HasIndex(h => h.UserId)
                .IsUnique();


            // Hayvan sahibi - Evcil hayvan ilişkisi
            builder.Entity<EvcilHayvan>()
                .HasOne(e => e.HayvanSahibi)
                .WithMany(h => h.EvcilHayvanlar)
                .HasForeignKey(e => e.HayvanSahibiId)
                .OnDelete(DeleteBehavior.Restrict);


        }
    }
}
