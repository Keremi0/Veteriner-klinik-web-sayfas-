

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.Services;
using webproglamlamaproje.ViewModels;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Member")]
    [ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
    public class MemberController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ILogger<MemberController> _logger;

        public MemberController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            ILogger<MemberController> logger)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        // Hayvan sahibi kişisel paneli

        [HttpGet]
        public async Task<IActionResult> Index(
           [FromServices] AsiTakipServisi asiTakipServisi)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var hayvanSahibi = await _context.HayvanSahipleri
                .AsNoTracking()
                .Include(h => h.User)
                .FirstOrDefaultAsync(h => h.UserId == userId);

            if (hayvanSahibi == null)
            {
                return RedirectToAction(nameof(ProfilOlustur));
            }

            // Evcil hayvan istatistikleri
            var hayvanTurleri = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e =>
                    e.HayvanSahibiId ==
                    hayvanSahibi.HayvanSahibiId)
                .Select(e => e.Tur)
                .ToListAsync();

            ViewData["ToplamHayvan"] = hayvanTurleri.Count;

            ViewData["KediSayisi"] = hayvanTurleri.Count(t =>
                string.Equals(
                    t.Trim(),
                    "Kedi",
                    StringComparison.OrdinalIgnoreCase));

            ViewData["KopekSayisi"] = hayvanTurleri.Count(t =>
                string.Equals(
                    t.Trim(),
                    "Köpek",
                    StringComparison.OrdinalIgnoreCase));

            // Yeni aşı istatistikleri
            ViewData["AsiIstatistikleri"] =
                await asiTakipServisi
                    .PanelIstatistikleriGetirAsync(
                        User,
                        "Member");


            return View(hayvanSahibi);
        }


        // Profil oluşturma formu
        [HttpGet]
        public async Task<IActionResult> ProfilOlustur()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            bool profilVar = await _context.HayvanSahipleri
                .AnyAsync(h => h.UserId == user.Id);

            if (profilVar)
            {
                return RedirectToAction(nameof(Index));
            }

            var model = new HayvanSahibiProfilViewModel
            {
                Telefon = user.PhoneNumber
            };

            ViewData["Email"] = user.Email;

            return View(model);
        }


        // Profil düzenleme formu
        [HttpGet]
        public async Task<IActionResult> ProfilDuzenle()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var hayvanSahibi = await _context.HayvanSahipleri
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.UserId == user.Id);

            if (hayvanSahibi == null)
            {
                return RedirectToAction(nameof(ProfilOlustur));
            }

            var model = new HayvanSahibiProfilViewModel
            {
                Ad = hayvanSahibi.Ad,
                Soyad = hayvanSahibi.Soyad,
                Telefon = user.PhoneNumber,
                Adres = hayvanSahibi.Adres
            };

            ViewData["Email"] = user.Email;

            return View(model);
        }


        // Hayvan sahibi profilini kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProfilOlustur(
            HayvanSahibiProfilViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            ViewData["Email"] = user.Email;

            // Aynı kullanıcı ikinci profil oluşturamaz
            bool profilVar = await _context.HayvanSahipleri
                .AnyAsync(h => h.UserId == user.Id);

            if (profilVar)
            {
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var telefon = string.IsNullOrWhiteSpace(model.Telefon)
                ? null
                : model.Telefon.Trim();

            bool telefonDegisti = user.PhoneNumber != telefon;

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                // Telefon bilgisini Identity tablosunda güncelle
                if (telefonDegisti)
                {
                    var telefonResult = await _userManager
                        .SetPhoneNumberAsync(user, telefon);

                    if (!telefonResult.Succeeded)
                    {
                        foreach (var error in telefonResult.Errors)
                        {
                            ModelState.AddModelError(
                                nameof(model.Telefon),
                                error.Description);
                        }

                        await transaction.RollbackAsync();

                        return View(model);
                    }
                }

                // Yeni hayvan sahibi profili
                var hayvanSahibi = new HayvanSahibi
                {
                    Ad = model.Ad.Trim(),
                    Soyad = model.Soyad.Trim(),

                    Adres = string.IsNullOrWhiteSpace(model.Adres)
                        ? null
                        : model.Adres.Trim(),

                    UserId = user.Id,
                    KayitTarihi = DateTime.UtcNow
                };

                _context.HayvanSahipleri.Add(hayvanSahibi);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Hayvan sahibi profili oluşturulamadı.");

                ModelState.AddModelError(
                    string.Empty,
                    "Profil oluşturulurken bir hata oluştu.");

                return View(model);
            }

            // Telefon değişikliğinden sonra Identity oturumunu yenile
            if (telefonDegisti)
            {
                await _signInManager.RefreshSignInAsync(user);
            }

            TempData["Basari"] =
                "Hayvan sahibi profiliniz başarıyla oluşturuldu.";

            return RedirectToAction(nameof(Index));
        }


        // Profil bilgilerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProfilDuzenle(
            HayvanSahibiProfilViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            ViewData["Email"] = user.Email;

            // Yalnızca giriş yapan kullanıcının profilini getir
            var hayvanSahibi = await _context.HayvanSahipleri
                .FirstOrDefaultAsync(h => h.UserId == user.Id);

            if (hayvanSahibi == null)
            {
                return RedirectToAction(nameof(ProfilOlustur));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var telefon = string.IsNullOrWhiteSpace(model.Telefon)
                ? null
                : model.Telefon.Trim();

            bool telefonDegisti = user.PhoneNumber != telefon;

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                // Telefon bilgisini Identity tablosunda güncelle
                if (telefonDegisti)
                {
                    var telefonResult = await _userManager
                        .SetPhoneNumberAsync(user, telefon);

                    if (!telefonResult.Succeeded)
                    {
                        foreach (var error in telefonResult.Errors)
                        {
                            ModelState.AddModelError(
                                nameof(model.Telefon),
                                error.Description);
                        }

                        await transaction.RollbackAsync();

                        return View(model);
                    }
                }

                // Hayvan sahibi profilini güncelle
                hayvanSahibi.Ad = model.Ad.Trim();

                hayvanSahibi.Soyad = model.Soyad.Trim();

                hayvanSahibi.Adres =
                    string.IsNullOrWhiteSpace(model.Adres)
                        ? null
                        : model.Adres.Trim();

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Hayvan sahibi profili güncellenemedi.");

                ModelState.AddModelError(
                    string.Empty,
                    "Profil güncellenirken bir hata oluştu.");

                return View(model);
            }

            // Telefon değiştiyse mevcut oturumu yenile
            if (telefonDegisti)
            {
                await _signInManager.RefreshSignInAsync(user);
            }

            TempData["Basari"] =
                "Profil bilgileriniz başarıyla güncellendi.";

            return RedirectToAction(nameof(Index));
        }

    }
}
