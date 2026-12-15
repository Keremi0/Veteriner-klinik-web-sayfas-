using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.ViewModels;

namespace webproglamlamaproje.Services
{
    public class RandevuServisi
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RandevuServisi> _logger;

        public const int SaatAraligiDakika = 15;
        public const int MaksimumRandevuGun = 90;

        public RandevuServisi(
            ApplicationDbContext context,
            ILogger<RandevuServisi> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Veterinerin kendi randevularını getir
        public IQueryable<Randevu> VeterinerRandevulari(
            ClaimsPrincipal kullanici)
        {
            var userId = kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);

            bool yetkili =
                kullanici.Identity?.IsAuthenticated == true &&
                kullanici.IsInRole("Veteriner") &&
                !string.IsNullOrEmpty(userId);

            return _context.Randevular
                .AsNoTracking()
                .Where(r =>
                    yetkili &&
                    r.Veteriner.UserId == userId &&
                    r.Veteriner.AktifMi);
        }

        // Kullanıcının rolüne göre randevu sorgusu
        private IQueryable<Randevu> YonetimSorgusu(
          ClaimsPrincipal kullanici,
          string rol)
        {
            if (rol == "Veteriner")
            {
                return VeterinerRandevulari(kullanici);
            }

            if (rol == "Admin" &&
                kullanici.Identity?.IsAuthenticated == true &&
                kullanici.IsInRole("Admin"))
            {
                return _context.Randevular.AsNoTracking();
            }

            return _context.Randevular
                .AsNoTracking()
                .Where(r => false);
        }

        public static bool OnaylanabilirMi(Randevu randevu)
        {
            return randevu.Durum == RandevuDurum.Bekliyor &&
                   randevu.BaslangicTarihi > Simdi();
        }

        public static bool ReddedilebilirMi(Randevu randevu)
        {
            return randevu.Durum == RandevuDurum.Bekliyor;
        }

        public static bool YonetimIptalEdebilirMi(Randevu randevu)
        {
            return randevu.Durum == RandevuDurum.Bekliyor ||
                   randevu.Durum == RandevuDurum.Onaylandi;
        }

        // Giriş yapan kullanıcının randevularını getir
        public IQueryable<Randevu> KendiRandevularim(
            ClaimsPrincipal kullanici)
        {
            var userId = MemberIdGetir(kullanici);

            return _context.Randevular
                .AsNoTracking()
                .Where(r =>
                    userId != null &&
                    r.EvcilHayvan.HayvanSahibi.UserId == userId);
        }

        // Randevu düzenlenebilir mi?
        public static bool DuzenlenebilirMi(Randevu randevu)
        {
            return randevu.Durum == RandevuDurum.Bekliyor &&
                   randevu.BaslangicTarihi > Simdi();
        }

        // Randevu iptal edilebilir mi?
        public static bool IptalEdilebilirMi(Randevu randevu)
        {
            return
                (randevu.Durum == RandevuDurum.Bekliyor ||
                 randevu.Durum == RandevuDurum.Onaylandi) &&
                randevu.BaslangicTarihi > Simdi();
        }

        // Türkiye yerel saatini getir
        public static DateTime Simdi()
        {
            var saatDilimi = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows()
                    ? "Turkey Standard Time"
                    : "Europe/Istanbul");

            return TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                saatDilimi);
        }

        // Giriş yapan Member kullanıcısını belirle
        private static string? MemberIdGetir(
            ClaimsPrincipal kullanici)
        {
            if (kullanici.Identity?.IsAuthenticated != true ||
                !kullanici.IsInRole("Member"))
            {
                return null;
            }

            return kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);
        }

        // Hayvanın giriş yapan üyeye ait olup olmadığını kontrol et
        private async Task<bool> HayvanSahibiMiAsync(
            string userId,
            int hayvanId)
        {
            return await _context.EvcilHayvanlar
                .AnyAsync(e =>
                    e.EvcilHayvanId == hayvanId &&
                    e.HayvanSahibi.UserId == userId);
        }

        // Randevu tarihinin geçerliliğini kontrol et
        private static bool TarihGecerli(
            DateOnly tarih,
            DateTime simdi)
        {
            var bugun = DateOnly.FromDateTime(simdi);

            return tarih >= bugun &&
                   tarih <= bugun.AddDays(MaksimumRandevuGun);
        }

        // Aktif ve kliniğe ait hizmeti getir
        private async Task<Hizmet?> HizmetGetirAsync(
            int klinikId,
            int hizmetId)
        {
            bool klinikAktif = await _context.Klinikler
                .AnyAsync(k =>
                    k.KlinikId == klinikId &&
                    k.AktifMi);

            if (!klinikAktif)
            {
                return null;
            }

            return await _context.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.HizmetId == hizmetId &&
                    h.KlinikId == klinikId &&
                    h.AktifMi &&
                    h.SureDakika > 0 &&
                    h.SureDakika <= 1440 &&
                    h.Ucret >= 0);
        }

        // Seçilen hizmeti verebilen veterinerler
        private IQueryable<Veteriner> VeterinerSorgusu(
            int klinikId,
            int hizmetId)
        {
            return _context.Veterinerler
                .AsNoTracking()
                .Where(v =>
                    v.KlinikId == klinikId &&
                    v.AktifMi &&
                    _context.VeterinerHizmetleri.Any(vh =>
                        vh.VeterinerId == v.VeterinerId &&
                        vh.HizmetId == hizmetId));
        }

        // Veteriner seçim listesini oluştur
        public async Task<List<VeterinerSecenegi>>
            VeterinerleriGetirAsync(
                ClaimsPrincipal kullanici,
                int klinikId,
                int hizmetId)
        {
            if (MemberIdGetir(kullanici) == null)
            {
                return new List<VeterinerSecenegi>();
            }

            var hizmet = await HizmetGetirAsync(
                klinikId, hizmetId);

            if (hizmet == null)
            {
                return new List<VeterinerSecenegi>();
            }

            return await VeterinerSorgusu(
                    klinikId, hizmetId)
                .OrderBy(v => v.Ad)
                .ThenBy(v => v.Soyad)
                .Select(v => new VeterinerSecenegi(
                    v.VeterinerId,
                    v.Ad + " " + v.Soyad))
                .ToListAsync();
        }

        // Randevu saatini meşgul eden kayıtlar
        private IQueryable<Randevu> AktifRandevular()
        {
            return _context.Randevular
                .AsNoTracking()
                .Where(r =>
                    r.Durum == RandevuDurum.Bekliyor ||
                    r.Durum == RandevuDurum.Onaylandi ||
                    r.Durum == RandevuDurum.Tamamlandi);
        }

        // İki zaman aralığı çakışıyor mu?
        public static bool CakisiyorMu(
            DateTime yeniBaslangic,
            DateTime yeniBitis,
            DateTime mevcutBaslangic,
            DateTime mevcutBitis)
        {
            return yeniBaslangic < mevcutBitis &&
                   yeniBitis > mevcutBaslangic;
        }

        // Klinik ve veteriner çalışma saatlerine göre
        // uygun randevu saatlerini hesapla
        private async Task<List<RandevuSaatSecenegi>>
            SaatleriHesaplaAsync(
                Hizmet hizmet,
                int veterinerId,
                int hayvanId,
                DateOnly tarih,
                DateTime simdi,
                int? haricRandevuId = null,
                int? kayitliSureDakika = null)
        {
            var uygunSaatler =
                new List<RandevuSaatSecenegi>();

            var gun = tarih.DayOfWeek;

            // Kliniğin çalışma saatleri
            var klinikSaatleri =
                await _context.KlinikCalismaSaatleri
                    .AsNoTracking()
                    .Where(k =>
                        k.KlinikId == hizmet.KlinikId &&
                        k.Gun == gun &&
                        !k.KapaliMi)
                    .ToListAsync();

            // Veterinerin müsaitlik saatleri
            var veterinerSaatleri =
                await _context.VeterinerMusaitlikleri
                    .AsNoTracking()
                    .Where(v =>
                        v.VeterinerId == veterinerId &&
                        v.Gun == gun &&
                        !v.IzinliMi)
                    .ToListAsync();

            // Klinik kapalı veya veteriner izinliyse
            if (klinikSaatleri.Count == 0 ||
                veterinerSaatleri.Count == 0)
            {
                return uygunSaatler;
            }

            var gunBaslangici =
                tarih.ToDateTime(TimeOnly.MinValue);

            var gunBitisi =
                gunBaslangici.AddDays(1);

            // Veterinerin veya hayvanın mevcut randevuları
            var mevcutRandevular = await AktifRandevular()
                .Where(r =>
                    (!haricRandevuId.HasValue ||
                     r.RandevuId != haricRandevuId.Value) &&

                    (r.VeterinerId == veterinerId ||
                     r.EvcilHayvanId == hayvanId) &&

                     r.BaslangicTarihi < gunBitisi &&
                     r.BitisTarihi > gunBaslangici)
                .Select(r => new
                {
                  r.BaslangicTarihi,
                  r.BitisTarihi
                })
                .ToListAsync();

            // Gün içerisindeki saatleri 15 dakikalık üret
            for (int dakika = 0;
                 dakika < 1440;
                 dakika += SaatAraligiDakika)
            {
                var baslangic =
                    gunBaslangici.AddMinutes(dakika);

                var bitis = baslangic.AddMinutes(
                    kayitliSureDakika ?? hizmet.SureDakika);

                // Geçmiş saatler veya günü aşan randevular
                if (baslangic <= simdi ||
                    bitis > gunBitisi)
                {
                    continue;
                }

                // Randevunun tamamı klinik saatlerinde mi?
                bool klinikUygun = klinikSaatleri.Any(k =>
                    baslangic >= tarih.ToDateTime(
                        k.AcilisSaati) &&
                    bitis <= tarih.ToDateTime(
                        k.KapanisSaati));

                if (!klinikUygun)
                {
                    continue;
                }

                // Randevunun tamamı veteriner saatlerinde mi?
                bool veterinerUygun =
                    veterinerSaatleri.Any(v =>
                        baslangic >= tarih.ToDateTime(
                            v.BaslangicSaati) &&
                        bitis <= tarih.ToDateTime(
                            v.BitisSaati));

                if (!veterinerUygun)
                {
                    continue;
                }

                // Mevcut randevularla çakışma var mı?
                bool cakismaVar = mevcutRandevular.Any(r =>
                    CakisiyorMu(
                        baslangic,
                        bitis,
                        r.BaslangicTarihi,
                        r.BitisTarihi));

                if (cakismaVar)
                {
                    continue;
                }

                uygunSaatler.Add(
                    new RandevuSaatSecenegi(
                        baslangic,
                        bitis));
            }

            return uygunSaatler;
        }

        // Randevu onaylanabilir mi?
        private async Task<bool> OnayIcinUygunMuAsync(
           Randevu randevu)
        {
            if (!OnaylanabilirMi(randevu))
            {
                return false;
            }

            var hizmet = await HizmetGetirAsync(
                randevu.KlinikId,
                randevu.HizmetId);

            if (hizmet == null)
            {
                return false;
            }

            bool veterinerUygun = await VeterinerSorgusu(
                    randevu.KlinikId,
                    randevu.HizmetId)
                .AnyAsync(v =>
                    v.VeterinerId == randevu.VeterinerId);

            if (!veterinerUygun)
            {
                return false;
            }

            var uygunSaatler = await SaatleriHesaplaAsync(
                hizmet,
                randevu.VeterinerId,
                randevu.EvcilHayvanId,
                DateOnly.FromDateTime(randevu.BaslangicTarihi),
                Simdi(),
                randevu.RandevuId,
                randevu.SureDakika);

            return uygunSaatler.Any(s =>
                s.Baslangic == randevu.BaslangicTarihi &&
                s.Bitis == randevu.BitisTarihi);
        }

        // Kullanıcıya uygun saatleri getir
        public async Task<RandevuSaatSonucu>
            UygunSaatleriGetirAsync(
                ClaimsPrincipal kullanici,
                int hayvanId,
                int klinikId,
                int hizmetId,
                int veterinerId,
                DateOnly tarih,
                int? haricRandevuId = null)
        {
            var userId = MemberIdGetir(kullanici);

            if (userId == null)
            {
                return new(false,
                    "Randevu alma yetkiniz bulunmuyor.",
                    Array.Empty<RandevuSaatSecenegi>());
            }

            if (!await HayvanSahibiMiAsync(userId, hayvanId))
            {
                return new(false,
                    "Geçerli bir evcil hayvan seçiniz.",
                    Array.Empty<RandevuSaatSecenegi>());
            }

            if (haricRandevuId.HasValue)
            {
                var randevu = await KendiRandevularim(kullanici)
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == haricRandevuId.Value);

                if (randevu == null ||
                    !DuzenlenebilirMi(randevu))
                {
                    return new(
                        false,
                        "Bu randevu düzenlenemez.",
                        Array.Empty<RandevuSaatSecenegi>());
                }
            }

            var simdi = Simdi();

            if (!TarihGecerli(tarih, simdi))
            {
                return new(false,
                    "Geçerli bir randevu tarihi seçiniz.",
                    Array.Empty<RandevuSaatSecenegi>());
            }

            var hizmet = await HizmetGetirAsync(
                klinikId, hizmetId);

            if (hizmet == null)
            {
                return new(false,
                    "Seçilen hizmet kullanılamıyor.",
                    Array.Empty<RandevuSaatSecenegi>());
            }

            bool veterinerUygun =
                await VeterinerSorgusu(klinikId, hizmetId)
                    .AnyAsync(v =>
                        v.VeterinerId == veterinerId);

            if (!veterinerUygun)
            {
                return new(false,
                    "Veteriner seçilen hizmeti veremiyor.",
                    Array.Empty<RandevuSaatSecenegi>());
            }

            var saatler = await SaatleriHesaplaAsync(
                hizmet,
                veterinerId,
                hayvanId,
                tarih,
                simdi,
                haricRandevuId);


            return new(true, null, saatler);
        }

        // Güvenli randevu oluşturma
        public async Task<RandevuOlusturmaSonucu>
            RandevuOlusturAsync(
                ClaimsPrincipal kullanici,
                RandevuTalebi talep)
        {
            var userId = MemberIdGetir(kullanici);

            if (userId == null)
            {
                return new(false,
                    "Randevu alma yetkiniz bulunmuyor.",
                    null);
            }

            if (talep.Aciklama?.Length > 500)
            {
                return new(false,
                    "Açıklama en fazla 500 karakter olabilir.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                // Yetki, hizmet, veteriner ve uygun saatleri
                // transaction içinde tekrar kontrol et
                var sonuc = await UygunSaatleriGetirAsync(
                    kullanici,
                    talep.EvcilHayvanId,
                    talep.KlinikId,
                    talep.HizmetId,
                    talep.VeterinerId,
                    talep.Tarih);

                if (!sonuc.Basarili)
                {
                    return new(false, sonuc.Hata, null);
                }

                var baslangic =
                    talep.Tarih.ToDateTime(talep.Saat);

                var secilenSaat = sonuc.Saatler
                    .FirstOrDefault(s =>
                        s.Baslangic == baslangic);

                if (secilenSaat == null ||
                    baslangic <= Simdi())
                {
                    return new(false,
                        "Seçilen randevu saati artık uygun değil.",
                        null);
                }

                var hizmet = await HizmetGetirAsync(
                    talep.KlinikId,
                    talep.HizmetId);

                if (hizmet == null)
                {
                    return new(false,
                        "Hizmet bilgisi bulunamadı.",
                        null);
                }

                var randevu = new Randevu
                {
                    EvcilHayvanId = talep.EvcilHayvanId,

                    KlinikId = talep.KlinikId,

                    HizmetId = talep.HizmetId,

                    VeterinerId = talep.VeterinerId,

                    HizmetAdi = hizmet.HizmetAdi,

                    SureDakika = hizmet.SureDakika,

                    Ucret = hizmet.Ucret,

                    BaslangicTarihi = secilenSaat.Baslangic,

                    BitisTarihi = secilenSaat.Bitis,

                    Durum = RandevuDurum.Bekliyor,

                    Aciklama =
                        string.IsNullOrWhiteSpace(talep.Aciklama)
                            ? null
                            : talep.Aciklama.Trim(),

                    KayitTarihi = DateTime.UtcNow
                };

                _context.Randevular.Add(randevu);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new(
                    true,
                    null,
                    randevu.RandevuId);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Randevu oluşturulamadı.");

                // Başarısız kayıtların tekrar kaydedilmesini önle
                _context.ChangeTracker.Clear();

                return new(false,
                    "Randevu oluşturulamadı. " +
                    "Uygun saatleri yeniden kontrol ediniz.",
                    null);
            }
        }

        // Güvenli randevu güncelleme
        public async Task<RandevuOlusturmaSonucu>
            RandevuGuncelleAsync(
        ClaimsPrincipal kullanici,
        int id,
        RandevuTalebi talep,
        string? rowVersion)
        {
            if (talep.Aciklama?.Length > 500)
            {
                return new(false,
                    "Açıklama en fazla 500 karakter olabilir.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var randevu = await KendiRandevularim(kullanici)
                    .AsTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == id);

                if (randevu == null ||
                    !DuzenlenebilirMi(randevu))
                {
                    return new(false,
                        "Randevu bulunamadı veya düzenlenemez.",
                        null);
                }

                // Eşzamanlı güncelleme kontrolü
                if (Convert.ToBase64String(randevu.RowVersion)
                    != rowVersion)
                {
                    return new(false,
                        "Randevu başka bir işlem tarafından değiştirildi. " +
                        "Düzenleme ekranını yeniden açınız.",
                        null);
                }

                // Bütün uygunluk kontrollerini tekrar gerçekleştir
                var sonuc = await UygunSaatleriGetirAsync(
                    kullanici,
                    talep.EvcilHayvanId,
                    talep.KlinikId,
                    talep.HizmetId,
                    talep.VeterinerId,
                    talep.Tarih,
                    id);

                if (!sonuc.Basarili)
                {
                    return new(false, sonuc.Hata, null);
                }

                var baslangic =
                    talep.Tarih.ToDateTime(talep.Saat);

                var secilenSaat = sonuc.Saatler
                    .FirstOrDefault(s =>
                        s.Baslangic == baslangic);

                if (secilenSaat == null ||
                    baslangic <= Simdi() ||
                    !DuzenlenebilirMi(randevu))
                {
                    return new(false,
                        "Seçilen saat veya mevcut randevu artık uygun değil.",
                        null);
                }

                var hizmet = await HizmetGetirAsync(
                    talep.KlinikId,
                    talep.HizmetId);

                if (hizmet == null)
                {
                    return new(false,
                        "Hizmet bulunamadı.",
                        null);
                }

                // Randevu bilgilerini güncelle
                randevu.EvcilHayvanId = talep.EvcilHayvanId;

                randevu.KlinikId = talep.KlinikId;

                randevu.HizmetId = talep.HizmetId;

                randevu.VeterinerId = talep.VeterinerId;

                randevu.HizmetAdi = hizmet.HizmetAdi;

                randevu.SureDakika = hizmet.SureDakika;

                randevu.Ucret = hizmet.Ucret;

                randevu.BaslangicTarihi =
                    secilenSaat.Baslangic;

                randevu.BitisTarihi =
                    secilenSaat.Bitis;

                randevu.Aciklama =
                    string.IsNullOrWhiteSpace(talep.Aciklama)
                        ? null
                        : talep.Aciklama.Trim();

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new(true, null, id);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Randevu güncellenemedi.");

                _context.ChangeTracker.Clear();

                return new(false,
                    "Randevu güncellenemedi. " +
                    "Randevu bilgilerini yeniden kontrol ediniz.",
                    null);
            }
        }

        // Randevu onay, red veya iptal işlemi
        public async Task<RandevuOlusturmaSonucu>
         RandevuKararAsync(
            ClaimsPrincipal kullanici,
            string rol,
            int id,
            RandevuDurum yeniDurum,
            string? neden,
            string? rowVersion)
        {
            neden = neden?.Trim();

            if (neden?.Length > 500)
            {
                return new(false,
                    "İşlem nedeni en fazla 500 karakter olabilir.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var randevu = await YonetimSorgusu(
                        kullanici, rol)
                    .AsTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == id);

                if (randevu == null)
                {
                    return new(false,
                        "Randevu bulunamadı veya erişim yetkiniz yok.",
                        null);
                }

                // Eşzamanlı işlem kontrolü
                if (Convert.ToBase64String(randevu.RowVersion)
                    != rowVersion)
                {
                    return new(false,
                        "Randevu başka bir işlem tarafından değiştirildi. " +
                        "Sayfayı yeniden açınız.",
                        null);
                }

                switch (yeniDurum)
                {
                    case RandevuDurum.Onaylandi:

                        if (!await OnayIcinUygunMuAsync(randevu))
                        {
                            return new(false,
                                "Randevu onaylanamaz. Hizmet veya " +
                                "çalışma saatleri artık uygun değil.",
                                null);
                        }

                        if (!OnaylanabilirMi(randevu))
                        {
                            return new(false,
                                "Randevunun başlangıç zamanı geçmiş.",
                                null);
                        }

                        randevu.IslemNedeni = null;

                        break;

                    case RandevuDurum.Reddedildi:

                        if (!ReddedilebilirMi(randevu))
                        {
                            return new(false,
                                "Bu randevu reddedilemez.",
                                null);
                        }

                        if (string.IsNullOrWhiteSpace(neden))
                        {
                            return new(false,
                                "Ret nedeni belirtilmelidir.",
                                null);
                        }

                        randevu.IslemNedeni = neden;

                        break;

                    case RandevuDurum.IptalEdildi:

                        if (!YonetimIptalEdebilirMi(randevu))
                        {
                            return new(false,
                                "Bu randevu iptal edilemez.",
                                null);
                        }

                        if (string.IsNullOrWhiteSpace(neden))
                        {
                            return new(false,
                                "İptal nedeni belirtilmelidir.",
                                null);
                        }

                        randevu.IslemNedeni = neden;

                        break;

                    default:

                        return new(false,
                            "Geçersiz randevu işlemi.",
                            null);
                }

                randevu.Durum = yeniDurum;

                randevu.DurumDegisiklikTarihi =
                    DateTime.UtcNow;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Randevu {RandevuId}, {KullaniciId} tarafından " +
                    "{Durum} durumuna geçirildi.",
                    id,
                    kullanici.FindFirstValue(
                        ClaimTypes.NameIdentifier),
                    yeniDurum);

                return new(true, null, id);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Randevu durumu güncellenemedi.");

                _context.ChangeTracker.Clear();

                return new(false,
                    "Randevu durumu güncellenemedi. " +
                    "Tekrar deneyiniz.",
                    null);
            }
        }

        // Güvenli randevu iptali
        public async Task<RandevuOlusturmaSonucu>
            RandevuIptalEtAsync(
               ClaimsPrincipal kullanici,
               int id,
               string? rowVersion)
        {
            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var randevu = await KendiRandevularim(kullanici)
                    .AsTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == id);

                if (randevu == null)
                {
                    return new(false,
                        "Randevu bulunamadı.",
                        null);
                }

                if (!IptalEdilebilirMi(randevu))
                {
                    return new(false,
                        "Bu randevu iptal edilemez.",
                        null);
                }

                if (Convert.ToBase64String(randevu.RowVersion)
                    != rowVersion)
                {
                    return new(false,
                        "Randevu bilgileri değişmiş. " +
                        "İptal ekranını yeniden açınız.",
                        null);
                }

                randevu.Durum =
                    RandevuDurum.IptalEdildi;

                randevu.IslemNedeni =
                    "Hayvan sahibi tarafından iptal edildi.";

                randevu.DurumDegisiklikTarihi =
                    DateTime.UtcNow;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new(true, null, id);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Randevu iptal edilemedi.");

                _context.ChangeTracker.Clear();

                return new(false,
                    "Randevu iptal edilemedi. Tekrar deneyiniz.",
                    null);
            }
        }

        // Muayene yapılabilir mi?
        public static bool MuayeneYapilabilirMi(
             Randevu randevu)
        {
            return randevu.Durum == RandevuDurum.Onaylandi &&
                   randevu.BaslangicTarihi <= Simdi();
        }

        // Muayene notu düzenlenebilir mi?
        public static bool MuayeneNotuDuzenlenebilirMi(
             Randevu randevu)
        {
            return randevu.Durum == RandevuDurum.Tamamlandi;
        }

        // Muayene notunu kaydet
        public async Task<RandevuOlusturmaSonucu>
        MuayeneKaydetAsync(
            ClaimsPrincipal kullanici,
            int id,
            string? muayeneNotu,
            string? rowVersion)
        {
            muayeneNotu = muayeneNotu?.Trim();

            if (string.IsNullOrWhiteSpace(muayeneNotu))
            {
                return new(false,
                    "Muayene notu boş bırakılamaz.",
                    null);
            }

            if (muayeneNotu.Length > 2000)
            {
                return new(false,
                    "Muayene notu en fazla 2000 karakter olabilir.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                // Yalnızca giriş yapan veterinere ait randevu
                var randevu = await VeterinerRandevulari(kullanici)
                    .AsTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == id);

                if (randevu == null)
                {
                    return new(false,
                        "Randevu bulunamadı veya erişim yetkiniz yok.",
                        null);
                }

                // Eşzamanlı işlem kontrolü
                if (Convert.ToBase64String(randevu.RowVersion)
                    != rowVersion)
                {
                    return new(false,
                        "Randevu başka bir işlem tarafından değiştirildi. " +
                        "Muayene ekranını yeniden açınız.",
                        null);
                }

                bool yeniMuayene =
                    MuayeneYapilabilirMi(randevu);

                bool notDuzenleme =
                    MuayeneNotuDuzenlenebilirMi(randevu);

                if (!yeniMuayene && !notDuzenleme)
                {
                    return new(false,
                        "Bu randevu için muayene notu girilemez.",
                        null);
                }

                // Muayene notunu kaydet
                randevu.MuayeneNotu = muayeneNotu;

                // İlk defa tamamlanan muayene
                if (yeniMuayene)
                {
                    randevu.Durum =
                        RandevuDurum.Tamamlandi;

                    randevu.TamamlanmaTarihi =
                        DateTime.UtcNow;

                    randevu.DurumDegisiklikTarihi =
                        DateTime.UtcNow;

                    randevu.IslemNedeni = null;
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Randevu {RandevuId} muayene notu kaydedildi. " +
                    "Kullanıcı: {UserId}, Yeni muayene: {YeniMuayene}",
                    id,
                    kullanici.FindFirstValue(
                        ClaimTypes.NameIdentifier),
                    yeniMuayene);

                return new(true, null, id);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Muayene kaydedilemedi.");

                _context.ChangeTracker.Clear();

                return new(false,
                    "Muayene kaydedilemedi. Tekrar deneyiniz.",
                    null);
            }
        }

        // Veterinerin yetkili olduğu hastanın geçmişini getir
        public async Task<HastaGecmisiViewModel?>
           HastaGecmisiGetirAsync(
              ClaimsPrincipal kullanici,
              int hayvanId)
        {
            var userId = kullanici.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (kullanici.Identity?.IsAuthenticated != true ||
                !kullanici.IsInRole("Veteriner") ||
                string.IsNullOrEmpty(userId))
            {
                return null;
            }

            var veterinerId = await _context.Veterinerler
                .AsNoTracking()
                .Where(v =>
                    v.UserId == userId &&
                    v.AktifMi)
                .Select(v => (int?)v.VeterinerId)
                .FirstOrDefaultAsync();

            if (!veterinerId.HasValue)
            {
                return null;
            }

            // Manuel veya randevu üzerinden hasta yetkisi
            var hasta = await HastaYetkiServisi
                .YetkiliHastalar(
                    _context,
                    veterinerId.Value)
                .Include(e => e.HayvanSahibi)
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == hayvanId);

            if (hasta == null)
            {
                return null;
            }

            // Yetki sorgusunu sonraki sorgularda da koru
            var yetkiliHastaIdleri =
                HastaYetkiServisi.YetkiliHastalar(
                        _context,
                        veterinerId.Value)
                    .Select(e => e.EvcilHayvanId);

            var muayeneler = await VeterinerRandevulari(kullanici)
                .Where(r =>
                    r.EvcilHayvanId == hayvanId &&
                    r.Durum == RandevuDurum.Tamamlandi &&
                    yetkiliHastaIdleri.Contains(r.EvcilHayvanId))
                .OrderByDescending(r => r.BaslangicTarihi)
                .ToListAsync();

            var asiKayitlari = await _context.AsiKayitlari
                .AsNoTracking()
                .Where(a =>
                    a.EvcilHayvanId == hayvanId &&
                    a.VeterinerId == veterinerId.Value &&
                    yetkiliHastaIdleri.Contains(a.EvcilHayvanId))
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();

            return new HastaGecmisiViewModel
            {
                Hasta = hasta,

                Muayeneler = muayeneler,

                AsiKayitlari = asiKayitlari
            };
        }

        // Aşı uygulanabilir mi?
        public static bool AsiUygulanabilirMi(
          Randevu randevu)
        {
            return MuayeneYapilabilirMi(randevu);
        }

        // Randevuya ait aşı planlarını getir
        private IQueryable<AsiKaydi> RandevuAsiPlanSorgusu(
            Randevu randevu)
        {
            var yetkiliHastaIdleri =
                HastaYetkiServisi.YetkiliHastalar(
                        _context,
                        randevu.VeterinerId)
                    .Select(e => e.EvcilHayvanId);

            return _context.AsiKayitlari
                .AsNoTracking()
                .Where(a =>
                    a.EvcilHayvanId == randevu.EvcilHayvanId &&
                    a.VeterinerId == randevu.VeterinerId &&
                    yetkiliHastaIdleri.Contains(a.EvcilHayvanId) &&
                    a.SonrakiAsiTarihi.HasValue &&
                    !_context.AsiKayitlari.Any(b =>
                        b.OncekiAsiKaydiId == a.AsiKaydiId));
        }

        // Randevuya ait aşı planlarını getir
        public async Task<List<AsiPlanSecenegi>>
          RandevuAsiPlanlariGetirAsync(
        ClaimsPrincipal kullanici,
        int randevuId)
        {
            var randevu = await VeterinerRandevulari(kullanici)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == randevuId);

            if (randevu == null ||
                !AsiUygulanabilirMi(randevu))
            {
                return new List<AsiPlanSecenegi>();
            }

            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            var kayitlar = await RandevuAsiPlanSorgusu(randevu)
                .Where(a => a.UygulamaTarihi < bugun)
                .OrderBy(a => a.SonrakiAsiTarihi)
                .ToListAsync();

            return kayitlar.Select(a =>
                new AsiPlanSecenegi(
                    a.AsiKaydiId,
                    a.AsiAdi + " - Planlanan: " +
                    a.SonrakiAsiTarihi?.ToString("dd.MM.yyyy")))
                .ToList();
        }

        // Aşı uygulama işlemi
        public async Task<RandevuOlusturmaSonucu>
          RandevuAsiUygulaAsync(
        ClaimsPrincipal kullanici,
        int id,
        RandevuAsiViewModel model)
        {
            // MVC dışından gelen istekler için de doğrulama
            var hatalar = new List<ValidationResult>();

            bool modelGecerli = Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                hatalar,
                true);

            if (!modelGecerli)
            {
                return new(
                    false,
                    hatalar.FirstOrDefault()?.ErrorMessage
                        ?? "Geçersiz aşı bilgileri.",
                    null);
            }

            if (!model.UygulamaTarihi.HasValue ||
                string.IsNullOrWhiteSpace(model.MuayeneNotu))
            {
                return new(false,
                    "Uygulama tarihi ve muayene notu zorunludur.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                // Giriş yapan veterinere ait randevu
                var randevu = await VeterinerRandevulari(kullanici)
                    .AsTracking()
                    .Include(r => r.EvcilHayvan)
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == id);

                if (randevu == null)
                {
                    return new(false,
                        "Randevu bulunamadı veya yetkiniz yok.",
                        null);
                }

                // Eşzamanlı işlem kontrolü
                if (Convert.ToBase64String(randevu.RowVersion)
                    != model.RowVersion)
                {
                    return new(false,
                        "Randevu başka bir işlem tarafından değiştirildi. " +
                        "Sayfayı yeniden açınız.",
                        null);
                }

                if (!AsiUygulanabilirMi(randevu))
                {
                    return new(false,
                        "Bu randevu kapsamında aşı uygulanamaz.",
                        null);
                }

                // Randevuya daha önce aşı bağlanmış mı?
                bool asiVarMi = await _context.AsiKayitlari
                    .AnyAsync(a => a.RandevuId == id);

                if (asiVarMi)
                {
                    return new(false,
                        "Bu randevu için zaten aşı kaydı oluşturulmuş.",
                        null);
                }

                var uygulamaTarihi =
                    model.UygulamaTarihi.Value;

                var bugun =
                    DateOnly.FromDateTime(DateTime.Today);

                var randevuTarihi =
                    DateOnly.FromDateTime(
                        randevu.BaslangicTarihi);

                // Uygulama tarihi kontrolü
                if (uygulamaTarihi < randevuTarihi ||
                    uygulamaTarihi > bugun)
                {
                    return new(false,
                        "Aşı tarihi randevu tarihinden önce " +
                        "veya bugünden sonra olamaz.",
                        null);
                }

                if (uygulamaTarihi <
                    randevu.EvcilHayvan.DogumTarihi)
                {
                    return new(false,
                        "Aşı tarihi hayvanın doğum tarihinden önce olamaz.",
                        null);
                }

                if (model.SonrakiAsiTarihi.HasValue &&
                    model.SonrakiAsiTarihi.Value <= uygulamaTarihi)
                {
                    return new(false,
                        "Sonraki aşı tarihi uygulama tarihinden sonra olmalıdır.",
                        null);
                }

                string asiAdi;
                int? oncekiAsiId = null;

                // Mevcut aşı planını tamamlama
                if (model.OncekiAsiKaydiId.HasValue)
                {
                    var oncekiAsi =
                        await RandevuAsiPlanSorgusu(randevu)
                            .FirstOrDefaultAsync(a =>
                                a.AsiKaydiId ==
                                model.OncekiAsiKaydiId.Value);

                    if (oncekiAsi == null)
                    {
                        return new(false,
                            "Seçilen aşı planı bulunamadı, " +
                            "tamamlanmış veya yetkiniz dışında.",
                            null);
                    }

                    if (uygulamaTarihi <=
                        oncekiAsi.UygulamaTarihi)
                    {
                        return new(false,
                            "Yeni uygulama tarihi önceki aşıdan sonra olmalıdır.",
                            null);
                    }

                    asiAdi = oncekiAsi.AsiAdi;

                    oncekiAsiId = oncekiAsi.AsiKaydiId;
                }
                else
                {
                    // İlk defa yapılan aşı
                    asiAdi = model.AsiAdi?.Trim()
                        ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(asiAdi) ||
                        asiAdi.Length > 100)
                    {
                        return new(false,
                            "Geçerli bir aşı adı giriniz.",
                            null);
                    }
                }

                // Yeni aşı kaydı
                var yeniAsi = new AsiKaydi
                {
                    AsiAdi = asiAdi,

                    EvcilHayvanId = randevu.EvcilHayvanId,

                    VeterinerId = randevu.VeterinerId,

                    UygulamaTarihi = uygulamaTarihi,

                    SonrakiAsiTarihi = model.SonrakiAsiTarihi,

                    Aciklama =
                        string.IsNullOrWhiteSpace(model.Aciklama)
                            ? null
                            : model.Aciklama.Trim(),

                    OncekiAsiKaydiId = oncekiAsiId,

                    RandevuId = randevu.RandevuId,

                    KayitTarihi = DateTime.UtcNow
                };

                _context.AsiKayitlari.Add(yeniAsi);

                // Randevuyu tamamla
                var simdi = DateTime.UtcNow;

                randevu.MuayeneNotu =
                    model.MuayeneNotu.Trim();

                randevu.Durum =
                    RandevuDurum.Tamamlandi;

                randevu.TamamlanmaTarihi = simdi;

                randevu.DurumDegisiklikTarihi = simdi;

                randevu.IslemNedeni = null;

                // İki işlem birlikte kaydedilir
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Randevu {RandevuId} kapsamında " +
                    "{AsiKaydiId} numaralı aşı oluşturuldu.",
                    id,
                    yeniAsi.AsiKaydiId);

                return new(true, null, id);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Randevu aşı entegrasyonu başarısız.");

                _context.ChangeTracker.Clear();

                return new(false,
                    "Aşı ve randevu kaydedilemedi. " +
                    "Bilgileri kontrol ederek tekrar deneyiniz.",
                    null);
            }
        }

        public IQueryable<Randevu> AdminRandevulari(
            ClaimsPrincipal kullanici)
        {
            return YonetimSorgusu(
                kullanici,
                "Admin");
        }

        public static bool AdminSilinebilirMi(
             Randevu randevu)
        {
            return
                (randevu.Durum == RandevuDurum.Reddedildi ||
                 randevu.Durum == RandevuDurum.IptalEdildi)

                && randevu.AsiKaydi == null

                && randevu.TamamlanmaTarihi == null

                && string.IsNullOrWhiteSpace(
                    randevu.MuayeneNotu);
        }

        public async Task<RandevuOlusturmaSonucu>
           AdminRandevuSilAsync(
               ClaimsPrincipal kullanici,
               int id,
               string? rowVersion)
        {
            if (kullanici.Identity?.IsAuthenticated != true ||
                !kullanici.IsInRole("Admin"))
            {
                return new(false,
                    "Randevu silme yetkiniz bulunmuyor.",
                    null);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var randevu = await AdminRandevulari(kullanici)
                    .AsTracking()
                    .FirstOrDefaultAsync(r =>
                        r.RandevuId == id);

                if (randevu == null)
                {
                    return new(false,
                        "Randevu bulunamadı.",
                        null);
                }

                // Eşzamanlı işlem kontrolü
                if (Convert.ToBase64String(randevu.RowVersion)
                    != rowVersion)
                {
                    return new(false,
                        "Randevu bilgileri değişmiş. " +
                        "Silme ekranını yeniden açınız.",
                        null);
                }

                if (!AdminSilinebilirMi(randevu))
                {
                    return new(false,
                        "Bu randevu silinemez.",
                        null);
                }

                // İlişkili aşı kayıtlarını kontrol et
                bool asiKaydiVar = await _context.AsiKayitlari
                    .AnyAsync(a => a.RandevuId == id);

                if (asiKaydiVar)
                {
                    return new(false,
                        "Aşı kaydı bulunan randevu silinemez.",
                        null);
                }

                _context.Randevular.Remove(randevu);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Randevu {RandevuId}, Admin {UserId} " +
                    "tarafından silindi.",
                    id,
                    kullanici.FindFirstValue(
                        ClaimTypes.NameIdentifier));

                return new(true, null, id);
            }
            catch (Exception ex)
                when (ex is DbUpdateException ||
                      ex is SqlException)
            {
                _logger.LogError(
                    ex,
                    "Randevu silinemedi.");

                _context.ChangeTracker.Clear();

                return new(false,
                    "Randevu silinemedi. " +
                    "İlişkili kayıtları kontrol ediniz.",
                    null);
            }
        }

    }
}