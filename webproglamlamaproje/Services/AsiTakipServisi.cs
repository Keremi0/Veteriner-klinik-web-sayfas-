using System.Data;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using System.Security.Claims;
using webproglamlamaproje.ViewModels;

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

    }
}