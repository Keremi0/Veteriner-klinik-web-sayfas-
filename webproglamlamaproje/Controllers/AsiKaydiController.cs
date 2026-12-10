
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.ViewModels;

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

        public AsiKaydiController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            ILogger<AsiKaydiController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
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
            return _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => _context.VeterinerHastalari
                    .Any(vh =>
                        vh.EvcilHayvanId == e.EvcilHayvanId &&
                        vh.VeterinerId == veterinerId &&
                        vh.Veteriner.AktifMi));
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

        // Veterinerin kendi aşı kayıtları
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var veterinerId = await AktifVeterinerIdGetir();

            if (!veterinerId.HasValue)
            {
                return Forbid();
            }

            var yetkiliHastaIdleri =
                YetkiliHastalar(veterinerId.Value)
                    .Select(e => e.EvcilHayvanId);

            var kayitlar = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Where(a =>
                    a.VeterinerId == veterinerId.Value &&
                    yetkiliHastaIdleri.Contains(a.EvcilHayvanId))
                .OrderByDescending(a => a.UygulamaTarihi)
                .ThenByDescending(a => a.AsiKaydiId)
                .ToListAsync();

            return View(kayitlar);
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
    }
}
