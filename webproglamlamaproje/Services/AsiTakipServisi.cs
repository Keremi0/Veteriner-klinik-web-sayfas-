using System.Data;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using System.Security.Claims;
using webproglamlamaproje.ViewModels;
using Microsoft.Data.SqlClient;
using webproglamlamaproje.DTOs;

namespace webproglamlamaproje.Services
{
    public record AsiPlanSecenegi(int Id, string Metin);

    public class AsiTakipServisi
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AsiTakipServisi> _logger;

        public AsiTakipServisi(
            ApplicationDbContext context,
            ILogger<AsiTakipServisi> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Yaklaşan aşılar için gün sınırı
        public const int YaklasanGunSayisi = 7;

        // Tek bir aşı kaydının durumunu hesapla
        public static AsiDurum DurumHesapla(
            DateOnly? sonrakiAsiTarihi,
            bool tamamlandi,
            DateOnly bugun)
        {
            if (tamamlandi)
            {
                return AsiDurum.Tamamlandi;
            }

            if (!sonrakiAsiTarihi.HasValue)
            {
                return AsiDurum.Planlanmamis;
            }

            int kalanGun =
                sonrakiAsiTarihi.Value.DayNumber -
                bugun.DayNumber;

            if (kalanGun < 0)
            {
                return AsiDurum.Gecikmis;
            }

            if (kalanGun == 0)
            {
                return AsiDurum.Bugun;
            }

            if (kalanGun <= YaklasanGunSayisi)
            {
                return AsiDurum.Yaklasiyor;
            }

            return AsiDurum.Guncel;
        }

        // Tamamlanan önceki aşı planlarının ID değerleri
        private IQueryable<int> TamamlananPlanlar()
        {
            return _context.AsiKayitlari
                .Where(a => a.OncekiAsiKaydiId.HasValue)
                .Select(a => a.OncekiAsiKaydiId!.Value);
        }

        // Yetkilendirilmiş kayıtların durumlarını hesapla
        public async Task<Dictionary<int, AsiDurum>>
            DurumlariGetirAsync(
                IEnumerable<AsiKaydi> kayitlar,
                DateOnly bugun)
        {
            var liste = kayitlar.ToList();

            var idler = liste
                .Select(a => a.AsiKaydiId)
                .ToArray();

            if (idler.Length == 0)
            {
                return new Dictionary<int, AsiDurum>();
            }

            var tamamlananIdler =
                await TamamlananPlanlar()
                    .Where(id => idler.Contains(id))
                    .Distinct()
                    .ToListAsync();

            var tamamlananlar =
                tamamlananIdler.ToHashSet();

            return liste.ToDictionary(
                a => a.AsiKaydiId,
                a => DurumHesapla(
                    a.SonrakiAsiTarihi,
                    tamamlananlar.Contains(a.AsiKaydiId),
                    bugun));
        }

        // Duruma göre SQL Server üzerinde filtreleme
        public IQueryable<AsiKaydi> DurumaGoreFiltrele(
            IQueryable<AsiKaydi> sorgu,
            AsiDurum? durum,
            DateOnly bugun)
        {
            if (!durum.HasValue)
            {
                return sorgu;
            }

            var tamamlananlar = TamamlananPlanlar();

            if (durum == AsiDurum.Tamamlandi)
            {
                return sorgu.Where(a =>
                    tamamlananlar.Contains(a.AsiKaydiId));
            }

            // Tamamlanan planları diğer durumlardan çıkar
            sorgu = sorgu.Where(a =>
                !tamamlananlar.Contains(a.AsiKaydiId));

            var sinir =
                bugun.AddDays(YaklasanGunSayisi);

            return durum.Value switch
            {
                AsiDurum.Gecikmis => sorgu.Where(a =>
                    a.SonrakiAsiTarihi.HasValue &&
                    a.SonrakiAsiTarihi.Value < bugun),

                AsiDurum.Bugun => sorgu.Where(a =>
                    a.SonrakiAsiTarihi == bugun),

                AsiDurum.Yaklasiyor => sorgu.Where(a =>
                    a.SonrakiAsiTarihi.HasValue &&
                    a.SonrakiAsiTarihi.Value > bugun &&
                    a.SonrakiAsiTarihi.Value <= sinir),

                AsiDurum.Guncel => sorgu.Where(a =>
                    a.SonrakiAsiTarihi.HasValue &&
                    a.SonrakiAsiTarihi.Value > sinir),

                AsiDurum.Planlanmamis => sorgu.Where(a =>
                    !a.SonrakiAsiTarihi.HasValue),

                _ => sorgu
            };
        }

        // Aşı durumunun Türkçe karşılığı
        public static string DurumAdi(AsiDurum durum)
        {
            return durum switch
            {
                AsiDurum.Guncel => "Güncel",
                AsiDurum.Yaklasiyor => "Yaklaşıyor",
                AsiDurum.Bugun => "Bugün",
                AsiDurum.Gecikmis => "Gecikmiş",
                AsiDurum.Tamamlandi => "Tamamlandı",
                AsiDurum.Planlanmamis => "Planlanmamış",
                _ => "Bilinmiyor"
            };
        }

        // Aşı kaydının bağlanabileceği önceki planlar
        public async Task<List<AsiPlanSecenegi>>
            OncekiPlanlariGetirAsync(AsiKaydi kayit)
        {
            if (kayit.OncekiAsiKaydiId.HasValue)
            {
                return new List<AsiPlanSecenegi>();
            }

            var tamamlananlar = TamamlananPlanlar();

            var planlar = await _context.AsiKayitlari
                .AsNoTracking()
                .Where(a =>
                    a.EvcilHayvanId == kayit.EvcilHayvanId &&
                    a.UygulamaTarihi < kayit.UygulamaTarihi &&
                    a.SonrakiAsiTarihi.HasValue &&
                    !tamamlananlar.Contains(a.AsiKaydiId))
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();

            return planlar
                .Where(a => string.Equals(
                    a.AsiAdi.Trim(),
                    kayit.AsiAdi.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                .Select(a => new AsiPlanSecenegi(
                    a.AsiKaydiId,
                    $"#{a.AsiKaydiId} - {a.AsiAdi} - " +
                    $"Planlanan: {a.SonrakiAsiTarihi:dd.MM.yyyy}"))
                .ToList();
        }

        // Bir aşı kaydını önceki aşı planına bağla
        public async Task<(bool Bulundu, string? Hata)>
            PlanaBaglaAsync(
                IQueryable<AsiKaydi> yetkiliSorgu,
                int id,
                int oncekiId)
        {
            try
            {
                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                var kayit = await yetkiliSorgu
                    .AsTracking()
                    .FirstOrDefaultAsync(a =>
                        a.AsiKaydiId == id);

                if (kayit == null)
                {
                    return (false, null);
                }

                if (kayit.OncekiAsiKaydiId.HasValue)
                {
                    return (true,
                        "Bu kayıt zaten bir aşı planına bağlı.");
                }

                var onceki = await _context.AsiKayitlari
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a =>
                        a.AsiKaydiId == oncekiId &&
                        a.EvcilHayvanId == kayit.EvcilHayvanId);

                if (onceki == null ||
                    !onceki.SonrakiAsiTarihi.HasValue ||
                    onceki.UygulamaTarihi >= kayit.UygulamaTarihi ||
                    !string.Equals(
                        onceki.AsiAdi.Trim(),
                        kayit.AsiAdi.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    return (true,
                        "Geçerli bir önceki aşı planı seçiniz.");
                }

                bool tamamlanmis = await _context.AsiKayitlari
                    .AnyAsync(a =>
                        a.OncekiAsiKaydiId == oncekiId);

                if (tamamlanmis)
                {
                    return (true,
                        "Seçilen aşı planı zaten tamamlanmış.");
                }

                kayit.OncekiAsiKaydiId = oncekiId;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, null);
            }
            catch (Exception ex)
                when (ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex, "Aşı planı ilişkilendirilemedi.");

                return (true,
                    "Aşı planı ilişkilendirilemedi. Tekrar deneyiniz.");
            }

        }

        // Kullanıcı rolüne göre aşı istatistiklerini hesapla
        public async Task<AsiPanelIstatistikleri>
            PanelIstatistikleriGetirAsync(
                ClaimsPrincipal kullanici,
                string rol)
        {
            var userId = kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId) ||
                !kullanici.IsInRole(rol))
            {
                throw new UnauthorizedAccessException();
            }

            IQueryable<AsiKaydi> sorgu =
                _context.AsiKayitlari.AsNoTracking();

            switch (rol)
            {
                case "Admin":

                    // Admin bütün aşı kayıtlarını görebilir.
                    break;

                case "Veteriner":
                    {
                        var veterinerId = await _context.Veterinerler
                            .AsNoTracking()
                            .Where(v =>
                                v.UserId == userId &&
                                v.AktifMi)
                            .Select(v => (int?)v.VeterinerId)
                            .FirstOrDefaultAsync();

                        if (!veterinerId.HasValue)
                        {
                            return new AsiPanelIstatistikleri();
                        }

                        var yetkiliHastaIdleri =
                            HastaYetkiServisi.YetkiliHastalar(
                                    _context,
                                    veterinerId.Value)
                                .Select(e => e.EvcilHayvanId);

                        sorgu = sorgu.Where(a =>
                            a.VeterinerId == veterinerId.Value &&
                            yetkiliHastaIdleri.Contains(a.EvcilHayvanId));

                        break;
                    }

                case "Member":

                    // Üye yalnızca kendi hayvanlarının aşılarını görür.
                    sorgu = sorgu.Where(a =>
                        a.EvcilHayvan.HayvanSahibi.UserId == userId);

                    break;

                default:
                    throw new UnauthorizedAccessException();
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            return new AsiPanelIstatistikleri
            {
                ToplamAsi = await sorgu.CountAsync(),

                YaklasanAsi = await DurumaGoreFiltrele(
                    sorgu,
                    AsiDurum.Yaklasiyor,
                    bugun).CountAsync(),

                BugunkuAsi = await DurumaGoreFiltrele(
                    sorgu,
                    AsiDurum.Bugun,
                    bugun).CountAsync(),

                GecikmisAsi = await DurumaGoreFiltrele(
                    sorgu,
                    AsiDurum.Gecikmis,
                    bugun).CountAsync()
            };
        }

        // Aşı kaydının tamamlanabilir olup olmadığını kontrol et
        public static bool TamamlanabilirMi(
           AsiKaydi kayit,
           AsiDurum durum)
        {
            return kayit.SonrakiAsiTarihi.HasValue &&
                   durum != AsiDurum.Tamamlandi &&
                   durum != AsiDurum.Planlanmamis &&
                   kayit.UygulamaTarihi <
                       DateOnly.FromDateTime(DateTime.Today);
        }

        // Aşı kaydını tamamla ve yeni kaydı oluştur
        public async Task<(
          bool Basarili,
          string? Hata,
          int? YeniKayitId)>
          AsiTamamlaAsync(
            ClaimsPrincipal kullanici,
            int id,
            DateOnly uygulamaTarihi,
            DateOnly? sonrakiAsiTarihi,
            string? aciklama)
        {
            var userId = kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);

            // Rol kontrolü
            if (kullanici.Identity?.IsAuthenticated != true ||
                !kullanici.IsInRole("Veteriner") ||
                string.IsNullOrEmpty(userId))
            {
                return (false,
                    "Aşı tamamlama yetkiniz bulunmuyor.",
                    null);
            }

            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            // Tarih kontrolü
            if (uygulamaTarihi > bugun ||
                uygulamaTarihi == DateOnly.MinValue)
            {
                return (false,
                    "Geçerli bir uygulama tarihi giriniz.",
                    null);
            }

            if (sonrakiAsiTarihi.HasValue &&
                sonrakiAsiTarihi.Value <= uygulamaTarihi)
            {
                return (false,
                    "Sonraki aşı tarihi uygulama tarihinden sonra olmalıdır.",
                    null);
            }

            if (aciklama?.Length > 500)
            {
                return (false,
                    "Açıklama en fazla 500 karakter olabilir.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                // Aktif veterineri belirle
                var veterinerId = await _context.Veterinerler
                    .AsNoTracking()
                    .Where(v =>
                        v.UserId == userId &&
                        v.AktifMi)
                    .Select(v => (int?)v.VeterinerId)
                    .FirstOrDefaultAsync();

                if (!veterinerId.HasValue)
                {
                    return (false,
                        "Aktif veteriner hesabı bulunamadı.",
                        null);
                }

                // Manuel ve randevu üzerinden hasta yetkileri
                var yetkiliHastaIdleri =
                    HastaYetkiServisi.YetkiliHastalar(
                            _context,
                            veterinerId.Value)
                        .Select(e => e.EvcilHayvanId);

                // Veterinerin kendi yetkili aşı planını getir
                var oncekiKayit = await _context.AsiKayitlari
                    .AsNoTracking()
                    .Include(a => a.EvcilHayvan)
                    .FirstOrDefaultAsync(a =>
                        a.AsiKaydiId == id &&
                        a.VeterinerId == veterinerId.Value &&
                        yetkiliHastaIdleri.Contains(
                            a.EvcilHayvanId));

                if (oncekiKayit == null)
                {
                    return (false,
                        "Aşı kaydı bulunamadı veya erişim yetkiniz yok.",
                        null);
                }

                // Önceki aşı için plan bulunmalı
                if (!oncekiKayit.SonrakiAsiTarihi.HasValue)
                {
                    return (false,
                        "Bu kayıt için sonraki aşı planı bulunmuyor.",
                        null);
                }

                // Daha önce tamamlanmış mı?
                bool tamamlanmisMi =
                    await _context.AsiKayitlari.AnyAsync(a =>
                        a.OncekiAsiKaydiId == id);

                if (tamamlanmisMi)
                {
                    return (false,
                        "Bu aşı planı daha önce tamamlanmış.",
                        null);
                }

                // Yeni doz tarihi önceki dozdan sonra olmalı
                if (uygulamaTarihi <=
                    oncekiKayit.UygulamaTarihi)
                {
                    return (false,
                        "Yeni uygulama tarihi önceki aşı tarihinden sonra olmalıdır.",
                        null);
                }

                // Hayvan doğmadan önce aşı yapılamaz
                if (uygulamaTarihi <
                    oncekiKayit.EvcilHayvan.DogumTarihi)
                {
                    return (false,
                        "Uygulama tarihi hayvanın doğum tarihinden önce olamaz.",
                        null);
                }

                // Yeni aşı kaydını oluştur
                var yeniKayit = new AsiKaydi
                {
                    AsiAdi = oncekiKayit.AsiAdi,

                    EvcilHayvanId =
                        oncekiKayit.EvcilHayvanId,

                    VeterinerId =
                        veterinerId.Value,

                    UygulamaTarihi =
                        uygulamaTarihi,

                    SonrakiAsiTarihi =
                        sonrakiAsiTarihi,

                    Aciklama =
                        string.IsNullOrWhiteSpace(aciklama)
                            ? null
                            : aciklama.Trim(),

                    OncekiAsiKaydiId =
                        oncekiKayit.AsiKaydiId,

                    KayitTarihi =
                        DateTime.UtcNow
                };

                _context.AsiKayitlari.Add(yeniKayit);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Aşı planı {OncekiId} tamamlandı. " +
                    "Yeni aşı kaydı: {YeniId}, Veteriner: {VeterinerId}",
                    id,
                    yeniKayit.AsiKaydiId,
                    veterinerId.Value);

                return (
                    true,
                    null,
                    yeniKayit.AsiKaydiId);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Aşı tamamlama işlemi başarısız.");

                _context.ChangeTracker.Clear();

                return (false,
                    "Aşı tamamlanamadı. Sayfayı yenileyerek tekrar deneyiniz.",
                    null);
            }
        }

        public IQueryable<AsiKaydi> UyeAsiSorgusu(
            ClaimsPrincipal kullanici)
        {
            var userId = kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);

            bool yetkili =
                kullanici.Identity?.IsAuthenticated == true &&
                kullanici.IsInRole("Member") &&
                !string.IsNullOrEmpty(userId);

            return _context.AsiKayitlari
                .AsNoTracking()
                .Where(a =>
                    yetkili &&
                    a.EvcilHayvan.HayvanSahibi.UserId == userId);
        }

        public async Task<List<AsiTakvimiDto>?>
           UyeAsiTakvimiGetirAsync(
            ClaimsPrincipal kullanici,
            int hayvanId)
        {
            var userId = kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (kullanici.Identity?.IsAuthenticated != true ||
                !kullanici.IsInRole("Member") ||
                string.IsNullOrEmpty(userId))
            {
                return null;
            }

            bool hayvanYetkili = await _context.EvcilHayvanlar
                .AnyAsync(e =>
                    e.EvcilHayvanId == hayvanId &&
                    e.HayvanSahibi.UserId == userId);

            if (!hayvanYetkili)
            {
                return null;
            }

            var kayitlar = await UyeAsiSorgusu(kullanici)
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvanId == hayvanId)
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();

            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            var durumlar = await DurumlariGetirAsync(
                kayitlar,
                bugun);

            return kayitlar.Select(a =>
                new AsiTakvimiDto(
                    a.AsiKaydiId,
                    a.EvcilHayvan.Ad,
                    a.AsiAdi,
                    a.UygulamaTarihi,
                    a.SonrakiAsiTarihi,
                    DurumAdi(durumlar[a.AsiKaydiId])
                )).ToList();
        }

    }
}