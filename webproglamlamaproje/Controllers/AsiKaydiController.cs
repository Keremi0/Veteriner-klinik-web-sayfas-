
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.ViewModels;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Veteriner")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class AsiKaydiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<AsiKaydiController> _logger;
        private readonly AsiTakipServisi _asiTakipServisi;

        public AsiKaydiController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            ILogger<AsiKaydiController> logger,
            AsiTakipServisi asiTakipServisi)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
            _asiTakipServisi = asiTakipServisi;
        }

        // Giriş yapan aktif veterinerin ID değerini getir
        private async Task<int?> AktifVeterinerIdGetir()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _context.Veterinerler
                .AsNoTracking()
                .Where(v =>
                    v.UserId == userId &&
                    v.AktifMi)
                .Select(v => (int?)v.VeterinerId)
                .FirstOrDefaultAsync();
        }

        // Veterinerin yetkili olduğu hastalar
        private IQueryable<EvcilHayvan> YetkiliHastalar(
       int veterinerId)
        {
            return HastaYetkiServisi.YetkiliHastalar(
                _context,
                veterinerId);
        }

        // Hasta seçim listesini hazırla
        private async Task HastaListesiOlustur(
            int veterinerId,
            int? seciliHayvanId = null)
        {
            var hastalar = await YetkiliHastalar(veterinerId)
                .OrderBy(e => e.Ad)
                .Select(e => new
                {
                    e.EvcilHayvanId,

                    HastaAdi = e.Ad
                        + " - " + e.Tur
                        + " (" + e.HayvanSahibi.Ad
                        + " " + e.HayvanSahibi.Soyad
                        + ") - ID: " + e.EvcilHayvanId
                })
                .ToListAsync();

            ViewData["Hastalar"] = new SelectList(
                hastalar,
                "EvcilHayvanId",
                "HastaAdi",
                seciliHayvanId);

            ViewData["HastaSayisi"] = hastalar.Count;
        }


        // Veterinerin erişebileceği kendi aşı kayıtları
        private IQueryable<AsiKaydi> KendiAsiKayitlarim(
            int veterinerId)
        {
            var yetkiliHastaIdleri =
                YetkiliHastalar(veterinerId)
                    .Select(e => e.EvcilHayvanId);

            return _context.AsiKayitlari
                .Where(a =>
                    a.VeterinerId == veterinerId &&
                    yetkiliHastaIdleri.Contains(a.EvcilHayvanId));
        }


        

        // Yeni aşı kayıt ekranı
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            await HastaListesiOlustur(veterinerId.Value);

            var model = new AsiKaydiCreateViewModel
            {
                UygulamaTarihi =
                    DateOnly.FromDateTime(DateTime.Today)
            };

            return View(model);
        }

        // Aşı kayıtlarını filtreleme ve arama
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            int? hastaId,
            DateOnly? baslangic,
            DateOnly? bitis,
            AsiDurum? durum)
        {
            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest("Geçersiz filtre bilgisi.");
            }

            if (baslangic.HasValue &&
                bitis.HasValue &&
                baslangic.Value > bitis.Value)
            {
                TempData["Hata"] =
                    "Başlangıç tarihi bitiş tarihinden sonra olamaz.";

                return RedirectToAction(nameof(Index));
            }

            IQueryable<AsiKaydi> sorgu =
                KendiAsiKayitlarim(veterinerId.Value)
                    .AsNoTracking()
                    .Include(a => a.EvcilHayvan);

            // Filtreleme öncesi genel istatistikler
            ViewData["ToplamAsi"] =
                await sorgu.CountAsync();

            ViewData["AsiliHastaSayisi"] =
                await sorgu
                    .Select(a => a.EvcilHayvanId)
                    .Distinct()
                    .CountAsync();

            // Hasta ve aşı adına göre arama
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(a =>
                    a.AsiAdi.Contains(arama) ||
                    a.EvcilHayvan.Ad.Contains(arama) ||
                    a.EvcilHayvan.Tur.Contains(arama));
            }

            // Hasta filtreleme
            if (hastaId.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.EvcilHayvanId == hastaId.Value);
            }

            // Başlangıç tarihi
            if (baslangic.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.UygulamaTarihi >= baslangic.Value);
            }

            // Bitiş tarihi
            if (bitis.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.UygulamaTarihi <= bitis.Value);
            }

            // Hasta seçim listesi
            await HastaListesiOlustur(
                veterinerId.Value,
                hastaId);

            ViewData["Arama"] = arama;

            ViewData["Baslangic"] =
                baslangic?.ToString(
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture);

            ViewData["Bitis"] =
                bitis?.ToString(
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture);

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            // Aşı durumuna göre filtreleme
            sorgu = _asiTakipServisi.DurumaGoreFiltrele(
                sorgu,
                durum,
                bugun);

            var kayitlar = await sorgu
                .OrderByDescending(a => a.UygulamaTarihi)
                .ThenByDescending(a => a.AsiKaydiId)
                .ToListAsync();

            // Aşı durumlarını hesapla
            ViewData["AsiDurumlari"] =
                await _asiTakipServisi.DurumlariGetirAsync(
                    kayitlar,
                    bugun);

            ViewData["SeciliDurum"] = durum;

            return View(kayitlar);
        }

        // Aşı kaydı detaylarını görüntüle
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            var kayit = await KendiAsiKayitlarim(
                    veterinerId.Value)
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Include(a => a.Veteriner)
                .FirstOrDefaultAsync(a =>
                    a.AsiKaydiId == id);

            if (kayit == null)
            {
                return NotFound();
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var durumlar =
                await _asiTakipServisi.DurumlariGetirAsync(new[] { kayit },bugun);

            ViewData["AsiDurumu"] =
                durumlar[kayit.AsiKaydiId];

            var oncekiPlanlar =
                await _asiTakipServisi.OncekiPlanlariGetirAsync(kayit);

            ViewData["OncekiPlanlar"] = new SelectList(
                oncekiPlanlar,
                "Id",
                "Metin");

            return View(kayit);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return BadRequest("Aşı kayıt ID değeri gönderilmedi.");
            }

            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            var kayit = await KendiAsiKayitlarim(veterinerId.Value)
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.AsiKaydiId == id.Value);

            if (kayit == null)
            {
                return NotFound(
                    "Aşı kaydı bulunamadı veya erişim yetkiniz yok.");
            }

            var model = new AsiKaydiEditViewModel
            {
                AsiAdi = kayit.AsiAdi,
                UygulamaTarihi = kayit.UygulamaTarihi,
                SonrakiAsiTarihi = kayit.SonrakiAsiTarihi,
                Aciklama = kayit.Aciklama
            };

            ViewData["AsiKaydiId"] = kayit.AsiKaydiId;
            ViewData["HastaAdi"] = kayit.EvcilHayvan.Ad;
            ViewData["HastaTuru"] = kayit.EvcilHayvan.Tur;

            return View(model);
        }

        // Aşı kaydını tamamla ekranı
        [HttpGet]
        public async Task<IActionResult> Tamamla(int id)
        {
            var veterinerId =
                await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            var kayit = await KendiAsiKayitlarim(
                    veterinerId.Value)
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a =>
                    a.AsiKaydiId == id);

            if (kayit == null)
            {
                return NotFound();
            }

            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            var durumlar = await _asiTakipServisi
                .DurumlariGetirAsync(
                    new[] { kayit },
                    bugun);

            var durum = durumlar[kayit.AsiKaydiId];

            if (!AsiTakipServisi.TamamlanabilirMi(
                    kayit, durum))
            {
                TempData["PlanHata"] =
                    "Bu aşı planı tamamlanamaz.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            var model = new AsiTamamlamaViewModel
            {
                UygulamaTarihi = bugun
            };

            ViewData["Plan"] = kayit;

            return View(model);
        }


        // Yeni aşı kaydını oluştur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AsiKaydiCreateViewModel model)
        {
            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                await HastaListesiOlustur(
                    veterinerId.Value,
                    model.EvcilHayvanId);

                return View(model);
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                // Hasta yetkisini sunucu tarafında tekrar kontrol et
                var hasta = await YetkiliHastalar(
                        veterinerId.Value)
                    .FirstOrDefaultAsync(e =>
                        e.EvcilHayvanId == model.EvcilHayvanId);

                if (hasta == null)
                {
                    ModelState.AddModelError(
                        nameof(model.EvcilHayvanId),
                        "Bu hastaya erişim yetkiniz bulunmuyor.");
                }
                else if (model.UygulamaTarihi!.Value <
                         hasta.DogumTarihi)
                {
                    ModelState.AddModelError(
                        nameof(model.UygulamaTarihi),
                        "Aşı tarihi hayvanın doğum tarihinden " +
                        "önce olamaz.");
                }
                else
                {
                    var asiKaydi = new AsiKaydi
                    {
                        EvcilHayvanId = hasta.EvcilHayvanId,

                        VeterinerId = veterinerId.Value,

                        AsiAdi = model.AsiAdi.Trim(),

                        UygulamaTarihi =
                            model.UygulamaTarihi.Value,

                        SonrakiAsiTarihi =
                            model.SonrakiAsiTarihi,

                        Aciklama =
                            string.IsNullOrWhiteSpace(model.Aciklama)
                                ? null
                                : model.Aciklama.Trim(),

                        KayitTarihi = DateTime.UtcNow
                    };

                    _context.AsiKayitlari.Add(asiKaydi);

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    TempData["Basari"] =
                        "Aşı kaydı başarıyla oluşturuldu.";

                    return RedirectToAction(nameof(Index));
                }

                await transaction.RollbackAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Aşı kaydı oluşturulamadı.");

                ModelState.AddModelError(
                    string.Empty,
                    "Aşı kaydı oluşturulamadı. Tekrar deneyiniz.");
            }

            await HastaListesiOlustur(
                veterinerId.Value,
                model.EvcilHayvanId);

            return View(model);
        }

        // Aşı kaydı düzenleme ekranı
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, AsiKaydiEditViewModel model)
        {
            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                var kayit = await KendiAsiKayitlarim(
                        veterinerId.Value)
                    .Include(a => a.EvcilHayvan)
                    .FirstOrDefaultAsync(a =>
                        a.AsiKaydiId == id);

                if (kayit == null)
                {
                    return NotFound();
                }

                ViewData["AsiKaydiId"] = kayit.AsiKaydiId;

                ViewData["HastaAdi"] =
                    kayit.EvcilHayvan.Ad;

                ViewData["HastaTuru"] =
                    kayit.EvcilHayvan.Tur;

                // Aşı tarihi doğum tarihinden önce olamaz
                if (model.UygulamaTarihi.HasValue &&
                    model.UygulamaTarihi.Value <
                    kayit.EvcilHayvan.DogumTarihi)
                {
                    ModelState.AddModelError(
                        nameof(model.UygulamaTarihi),
                        "Aşı tarihi hayvanın doğum tarihinden " +
                        "önce olamaz.");
                }

                bool sonrakiDozVar =
                  await _context.AsiKayitlari.AnyAsync(a =>
                   a.OncekiAsiKaydiId == kayit.AsiKaydiId);

                bool oncekiPlanVar =
                    kayit.OncekiAsiKaydiId.HasValue;

                if (sonrakiDozVar || oncekiPlanVar)
                {
                    if (!string.Equals(
                            model.AsiAdi?.Trim(),
                            kayit.AsiAdi,
                            StringComparison.Ordinal))
                    {
                        ModelState.AddModelError(
                            nameof(model.AsiAdi),
                            "İlişkilendirilmiş aşının adı değiştirilemez.");
                    }

                    if (model.UygulamaTarihi != kayit.UygulamaTarihi)
                    {
                        ModelState.AddModelError(
                            nameof(model.UygulamaTarihi),
                            "İlişkilendirilmiş aşının uygulama tarihi değiştirilemez.");
                    }
                }

                if (sonrakiDozVar &&
                    model.SonrakiAsiTarihi != kayit.SonrakiAsiTarihi)
                {
                    ModelState.AddModelError(
                        nameof(model.SonrakiAsiTarihi),
                        "Tamamlanmış aşı planının tarihi değiştirilemez.");
                }

                if (kayit.RandevuId.HasValue)
                {
                    if (!string.Equals(
                        model.AsiAdi?.Trim(),
                        kayit.AsiAdi,
                        StringComparison.Ordinal))
                    {
                        ModelState.AddModelError(
                            nameof(model.AsiAdi),
                            "Randevuya bağlı aşının adı değiştirilemez.");
                    }

                    if (model.UygulamaTarihi != kayit.UygulamaTarihi)
                    {
                        ModelState.AddModelError(
                            nameof(model.UygulamaTarihi),
                            "Randevuya bağlı aşının uygulama tarihi değiştirilemez.");
                    }
                }

                if (!ModelState.IsValid)
                {
                    await transaction.RollbackAsync();

                    return View(model);
                }

                // Yalnızca izin verilen alanları güncelle
                kayit.AsiAdi = model.AsiAdi.Trim();

                kayit.UygulamaTarihi =
                    model.UygulamaTarihi!.Value;

                kayit.SonrakiAsiTarihi =
                    model.SonrakiAsiTarihi;

                kayit.Aciklama =
                    string.IsNullOrWhiteSpace(model.Aciklama)
                        ? null
                        : model.Aciklama.Trim();

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Basari"] =
                    "Aşı kaydı başarıyla güncellendi.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Aşı kaydı güncellenemedi.");

                TempData["Hata"] =
                    "Aşı kaydı güncellenemedi. Tekrar deneyiniz.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Aşı kaydını bir önceki aşı planına bağla
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlanaBagla(
           int id, int oncekiId)
        {
            if (!ModelState.IsValid ||
                id <= 0 || oncekiId <= 0)
            {
                return BadRequest();
            }

            var veterinerId =
                await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            var sonuc = await _asiTakipServisi
                .PlanaBaglaAsync(
                    KendiAsiKayitlarim(veterinerId.Value),
                    id,
                    oncekiId);

            if (!sonuc.Bulundu)
            {
                return NotFound();
            }

            if (sonuc.Hata != null)
            {
                TempData["PlanHata"] = sonuc.Hata;
            }
            else
            {
                TempData["PlanBasari"] =
                    "Önceki aşı planı tamamlandı.";
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }

        // Aşı kaydını tamamla ve yeni aşı planı oluştur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tamamla(
          int id,
          AsiTamamlamaViewModel model)
        {
            var veterinerId =
                await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            var kayit = await KendiAsiKayitlarim(
                    veterinerId.Value)
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a =>
                    a.AsiKaydiId == id);

            if (kayit == null)
            {
                return NotFound();
            }

            var durumlar = await _asiTakipServisi
                .DurumlariGetirAsync(
                    new[] { kayit },
                    DateOnly.FromDateTime(DateTime.Today));

            if (!AsiTakipServisi.TamamlanabilirMi(
                    kayit,
                    durumlar[kayit.AsiKaydiId]))
            {
                TempData["PlanHata"] =
                    "Bu aşı planı artık tamamlanamaz.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            ViewData["Plan"] = kayit;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var sonuc = await _asiTakipServisi
                .AsiTamamlaAsync(
                    User,
                    id,
                    model.UygulamaTarihi!.Value,
                    model.SonrakiAsiTarihi,
                    model.Aciklama);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(
                    string.Empty,
                    sonuc.Hata ??
                    "Aşı tamamlama işlemi başarısız.");

                return View(model);
            }

            TempData["PlanBasari"] =
                "Aşı başarıyla tamamlandı. Yeni aşı kaydı oluşturuldu.";

            return RedirectToAction(
                nameof(Details),
                new { id = sonuc.YeniKayitId });
        }

    }
}
