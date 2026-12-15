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

        public DbSet<AsiKaydi> AsiKayitlari { get; set; }

        public DbSet<VeterinerHasta> VeterinerHastalari { get; set; }

        public DbSet<Randevu> Randevular { get; set; }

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


            // Evcil hayvan - Aşı kaydı ilişkisi
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan)
                .WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            // Veteriner - Aşı kaydı ilişkisi
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.Veteriner)
                .WithMany(v => v.AsiKayitlari)
                .HasForeignKey(a => a.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Hayvanın aşı geçmişi sorguları için indeks
            builder.Entity<AsiKaydi>()
                .HasIndex(a => new
                {
                    a.EvcilHayvanId,
                    a.UygulamaTarihi
                });

            // Yaklaşan aşı tarihi sorguları için indeks
            builder.Entity<AsiKaydi>()
                .HasIndex(a => a.SonrakiAsiTarihi);


            // Veteriner - Hasta birleşik anahtarı
            builder.Entity<VeterinerHasta>()
                .HasKey(vh => new
                {
                    vh.VeterinerId,
                    vh.EvcilHayvanId
                });

            // Veteriner ilişkisi
            builder.Entity<VeterinerHasta>()
                .HasOne(vh => vh.Veteriner)
                .WithMany()
                .HasForeignKey(vh => vh.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Evcil hayvan ilişkisi
            builder.Entity<VeterinerHasta>()
                .HasOne(vh => vh.EvcilHayvan)
                .WithMany()
                .HasForeignKey(vh => vh.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            // Aşı kayıtları arasındaki doz ilişkisi
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.OncekiAsiKaydi)
                .WithOne(a => a.SonrakiDozKaydi)
                .HasForeignKey<AsiKaydi>(
                    a => a.OncekiAsiKaydiId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu - Evcil hayvan ilişkisi
            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany()
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu - Veteriner ilişkisi
            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany()
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu - Klinik ilişkisi
            builder.Entity<Randevu>()
                .HasOne(r => r.Klinik)
                .WithMany()
                .HasForeignKey(r => r.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu - Hizmet ilişkisi
            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Randevu ücretinin hassasiyeti
            builder.Entity<Randevu>()
                .Property(r => r.Ucret)
                .HasPrecision(18, 2);

            // Eşzamanlı güncelleme kontrolü
            builder.Entity<Randevu>()
                .Property(r => r.RowVersion)
                .IsRowVersion();

            // Veteriner randevularının çakışma kontrolü
            builder.Entity<Randevu>()
                .HasIndex(r => new
                {
                    r.VeterinerId,
                    r.BaslangicTarihi,
                    r.BitisTarihi
                });

            // Evcil hayvan randevularının kontrolü
            builder.Entity<Randevu>()
                .HasIndex(r => new
                {
                    r.EvcilHayvanId,
                    r.BaslangicTarihi,
                    r.BitisTarihi
                });

            // Durum ve tarih filtreleme
            builder.Entity<Randevu>()
                .HasIndex(r => new
                {
                    r.Durum,
                    r.BaslangicTarihi
                });

            builder.Entity<Randevu>()
               .ToTable("Randevular", tablo =>
               {
                   // Bitiş zamanı başlangıçtan sonra olmalı
                   tablo.HasCheckConstraint(
                       "CK_Randevu_Tarih",
                       "[BitisTarihi] > [BaslangicTarihi]");

                   // Hizmet süresi geçerli olmalı
                   tablo.HasCheckConstraint(
                       "CK_Randevu_Sure",
                       "[SureDakika] BETWEEN 1 AND 1440");

                   // Hizmet süresi ile randevu aralığı eşleşmeli
                   tablo.HasCheckConstraint(
                       "CK_Randevu_SureUyumu",
                       "DATEADD(MINUTE, [SureDakika], " +
                       "[BaslangicTarihi]) = [BitisTarihi]");

                   // Negatif ücret olamaz
                   tablo.HasCheckConstraint(
                       "CK_Randevu_Ucret",
                       "[Ucret] >= 0");

                   // Randevu durumu geçerli olmalı
                   tablo.HasCheckConstraint(
                       "CK_Randevu_Durum",
                       "[Durum] IN (0, 1, 2, 3, 4)");

                   // Muayene notu yalnızca tamamlanan randevuda bulunabilir
                   tablo.HasCheckConstraint(
                       "CK_Randevu_MuayeneNotu",
                       "[MuayeneNotu] IS NULL OR [Durum] = 4");

                   // Tamamlanma tarihi durumla uyumlu olmalı
                   tablo.HasCheckConstraint(
                       "CK_Randevu_Tamamlanma",
                       "([Durum] = 4 AND [TamamlanmaTarihi] IS NOT NULL) " +
                       "OR ([Durum] <> 4 AND [TamamlanmaTarihi] IS NULL)");
               });

            // Randevu - Aşı kaydı ilişkisi
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.Randevu)
                .WithOne(r => r.AsiKaydi)
                .HasForeignKey<AsiKaydi>(a => a.RandevuId)
                .OnDelete(DeleteBehavior.Restrict);

        }
    }
}
