
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
    public class HayvanSahibiYonetimController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<HayvanSahibiYonetimController> _logger;

        public HayvanSahibiYonetimController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            ILogger<HayvanSahibiYonetimController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // Yalnızca Member rolündeki hayvan sahipleri
        private IQueryable<HayvanSahibi> HayvanSahibiSorgusu()
        {
            var memberIds =
                from ur in _context.UserRoles
                join r in _context.Roles
                    on ur.RoleId equals r.Id
                where r.NormalizedName == "MEMBER"
                select ur.UserId;

            return _context.HayvanSahipleri
                .Include(h => h.User)
                .Where(h => memberIds.Contains(h.UserId));
        }

        // Hayvan sahiplerini listele ve filtrele
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama, string? durum)
        {
            var simdi = DateTimeOffset.UtcNow;

            var sorgu = HayvanSahibiSorgusu()
                .AsNoTracking();

            // Genel istatistikler
            var toplam = await sorgu.CountAsync();

            var kilitli = await sorgu.CountAsync(h =>
                h.User.LockoutEnabled &&
                h.User.LockoutEnd.HasValue &&
                h.User.LockoutEnd.Value > simdi);

            ViewData["Toplam"] = toplam;
            ViewData["Kilitli"] = kilitli;
            ViewData["Aktif"] = toplam - kilitli;

            // Arama işlemi
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(h =>
                    (h.Ad + " " + h.Soyad).Contains(arama) ||
                    (h.User.Email ?? "").Contains(arama) ||
                    (h.User.PhoneNumber ?? "").Contains(arama));
            }

            // Hesap durumu filtresi
            if (durum == "kilitli")
            {
                sorgu = sorgu.Where(h =>
                    h.User.LockoutEnabled &&
                    h.User.LockoutEnd.HasValue &&
                    h.User.LockoutEnd.Value > simdi);
            }
            else if (durum == "aktif")
            {
                sorgu = sorgu.Where(h =>
                    !h.User.LockoutEnabled ||
                    !h.User.LockoutEnd.HasValue ||
                    h.User.LockoutEnd.Value <= simdi);
            }

            ViewData["Arama"] = arama;
            ViewData["Durum"] = durum;

            var hayvanSahipleri = await sorgu
                .OrderBy(h => h.Ad)
                .ThenBy(h => h.Soyad)
                .ToListAsync();

            return View(hayvanSahipleri);
        }

        // Hayvan sahibi detayları
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var hayvanSahibi = await HayvanSahibiSorgusu()
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.HayvanSahibiId == id);

            if (hayvanSahibi == null)
            {
                return NotFound();
            }

            return View(hayvanSahibi);
        }

        // Kullanıcı hesabını kilitle veya aç
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HesapDurumu(
            int id, bool? kilitle)
        {
            if (!ModelState.IsValid || !kilitle.HasValue)
            {
                return BadRequest();
            }

            var hayvanSahibi = await HayvanSahibiSorgusu()
                .FirstOrDefaultAsync(h =>
                    h.HayvanSahibiId == id);

            if (hayvanSahibi == null)
            {
                return NotFound();
            }

            var user = hayvanSahibi.User;

            // Admin ve Veteriner hesaplarını koru
            var roller = await _userManager.GetRolesAsync(user);

            if (roller.Count != 1 ||
                !roller.Contains("Member"))
            {
                return Forbid();
            }

            try
            {
                await using var transaction =
                    await _context.Database
                        .BeginTransactionAsync();

                if (!user.LockoutEnabled)
                {
                    IdentityKontrol(
                        await _userManager
                            .SetLockoutEnabledAsync(user, true));
                }

                if (kilitle.Value)
                {
                    // Süresiz yönetici kilidi
                    IdentityKontrol(
                        await _userManager
                            .SetLockoutEndDateAsync(
                                user,
                                DateTimeOffset.MaxValue));
                }
                else
                {
                    // Hesap kilidini kaldır
                    IdentityKontrol(
                        await _userManager
                            .SetLockoutEndDateAsync(user, null));

                    IdentityKontrol(
                        await _userManager
                            .ResetAccessFailedCountAsync(user));
                }

                // Önceki oturumların geçersiz kılınması
                IdentityKontrol(
                    await _userManager
                        .UpdateSecurityStampAsync(user));

                await transaction.CommitAsync();

                TempData["Basari"] = kilitle.Value
                    ? "Kullanıcı hesabı başarıyla kilitlendi."
                    : "Kullanıcı hesabının kilidi kaldırıldı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Hayvan sahibi hesap durumu güncellenemedi.");

                TempData["Hata"] =
                    "Hesap durumu güncellenirken bir hata oluştu.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Identity işlem sonucunu kontrol et
        private static void IdentityKontrol(
            IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        result.Errors.Select(e => e.Code)));
            }
        }
    }
}
