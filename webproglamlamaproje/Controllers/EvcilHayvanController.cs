
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.ViewModels;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Member")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<EvcilHayvanController> _logger;

        public EvcilHayvanController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            ILogger<EvcilHayvanController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // Giriş yapan hayvan sahibini bul
        private async Task<HayvanSahibi?> HayvanSahibiniGetir()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _context.HayvanSahipleri
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.UserId == userId);
        }


        // Yalnızca giriş yapan üyeye ait hayvanı getir
        private IQueryable<EvcilHayvan> KendiHayvanlarim()
        {
            var userId = _userManager.GetUserId(User);

            return _context.EvcilHayvanlar
                .Where(e =>
                    userId != null &&
                    e.HayvanSahibi.UserId == userId);
        }


        // Kullanıcının evcil hayvanlarını listele
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var hayvanSahibi = await HayvanSahibiniGetir();

            if (hayvanSahibi == null)
            {
                return RedirectToAction(
                    "ProfilOlustur", "Member");
            }

            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => e.HayvanSahibiId == hayvanSahibi.HayvanSahibiId)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            ViewData["HayvanSahibiAdi"] =
                hayvanSahibi.Ad + " " + hayvanSahibi.Soyad;

            return View(hayvanlar);
        }

        // Yeni evcil hayvan kayıt formu
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var hayvanSahibi = await HayvanSahibiniGetir();

            if (hayvanSahibi == null)
            {
                return RedirectToAction(
                    "ProfilOlustur", "Member");
            }

            return View(new EvcilHayvanCreateViewModel());
        }


        // Evcil hayvan detaylarını görüntüle
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await KendiHayvanlarim()
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }


        // Evcil hayvan düzenleme formu
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await KendiHayvanlarim()
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            var model = new EvcilHayvanCreateViewModel
            {
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                Cinsiyet = hayvan.Cinsiyet,
                DogumTarihi = hayvan.DogumTarihi,

                Kilo = hayvan.Kilo.ToString(
                    "0.###",
                    new CultureInfo("tr-TR"))
            };

            ViewData["EvcilHayvanId"] = hayvan.EvcilHayvanId;

            return View(model);
        }


        // Evcil hayvan silme onay ekranı
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await KendiHayvanlarim()
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }


        // Yeni evcil hayvanı kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            EvcilHayvanCreateViewModel model)
        {
            var hayvanSahibi = await HayvanSahibiniGetir();

            if (hayvanSahibi == null)
            {
                return RedirectToAction(
                    "ProfilOlustur", "Member");
            }

            // Doğum tarihi kontrolü
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            if (model.DogumTarihi.HasValue &&
                (model.DogumTarihi.Value > bugun ||
                 model.DogumTarihi.Value == DateOnly.MinValue))
            {
                ModelState.AddModelError(
                    nameof(model.DogumTarihi),
                    "Geçerli bir doğum tarihi giriniz.");
            }

            // Cinsiyet doğrulaması
            if (!model.Cinsiyet.HasValue ||
                !Enum.IsDefined(model.Cinsiyet.Value))
            {
                ModelState.AddModelError(
                    nameof(model.Cinsiyet),
                    "Geçerli bir cinsiyet seçiniz.");
            }

            // Virgül ve nokta desteği
            bool kiloGecerli = decimal.TryParse(
                model.Kilo?.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal kilo);

            if (!kiloGecerli ||
                kilo < 0.001m ||
                kilo > 10000m)
            {
                ModelState.AddModelError(
                    nameof(model.Kilo),
                    "Kilo 0,001 ile 10000 kg arasında olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var evcilHayvan = new EvcilHayvan
            {
                Ad = model.Ad.Trim(),
                Tur = model.Tur.Trim(),
                Irk = model.Irk.Trim(),
                Cinsiyet = model.Cinsiyet!.Value,
                DogumTarihi = model.DogumTarihi!.Value,
                Kilo = kilo,

                // Sahiplik sunucu tarafında belirlenir
                HayvanSahibiId =
                    hayvanSahibi.HayvanSahibiId,

                KayitTarihi = DateTime.UtcNow,

                
            };

            try
            {
                _context.EvcilHayvanlar.Add(evcilHayvan);

                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Evcil hayvanınız başarıyla kaydedildi.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex, "Evcil hayvan kaydedilemedi.");

                ModelState.AddModelError(
                    string.Empty,
                    "Kayıt sırasında bir hata oluştu.");

                return View(model);
            }
        }


        // Evcil hayvan bilgilerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, EvcilHayvanCreateViewModel model)
        {
            var hayvan = await KendiHayvanlarim()
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            ViewData["EvcilHayvanId"] = hayvan.EvcilHayvanId;

            // Doğum tarihi kontrolü
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            if (model.DogumTarihi.HasValue &&
                (model.DogumTarihi.Value > bugun ||
                 model.DogumTarihi.Value == DateOnly.MinValue))
            {
                ModelState.AddModelError(
                    nameof(model.DogumTarihi),
                    "Geçerli bir doğum tarihi giriniz.");
            }

            // Cinsiyet kontrolü
            if (!model.Cinsiyet.HasValue ||
                !Enum.IsDefined(model.Cinsiyet.Value))
            {
                ModelState.AddModelError(
                    nameof(model.Cinsiyet),
                    "Geçerli bir cinsiyet seçiniz.");
            }

            // Kilo doğrulaması
            bool kiloGecerli = decimal.TryParse(
                model.Kilo?.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal kilo);

            if (!kiloGecerli ||
                kilo < 0.001m ||
                kilo > 10000m)
            {
                ModelState.AddModelError(
                    nameof(model.Kilo),
                    "Kilo 0,001 ile 10000 kg arasında olmalıdır.");
            }


            // Mevcut aşı kayıtlarıyla doğum tarihi uyumu
            if (model.DogumTarihi.HasValue)
            {
                bool uyumsuzAsiVar = await _context.AsiKayitlari
                    .AnyAsync(a =>
                        a.EvcilHayvanId == hayvan.EvcilHayvanId &&
                        a.UygulamaTarihi < model.DogumTarihi.Value);

                if (uyumsuzAsiVar)
                {
                    ModelState.AddModelError(
                        nameof(model.DogumTarihi),
                        "Doğum tarihi mevcut aşı kayıtlarından " +
                        "sonra olamaz.");
                }
            }


            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Yalnızca izin verilen alanları güncelle
            hayvan.Ad = model.Ad.Trim();
            hayvan.Tur = model.Tur.Trim();
            hayvan.Irk = model.Irk.Trim();
            hayvan.Cinsiyet = model.Cinsiyet!.Value;
            hayvan.DogumTarihi = model.DogumTarihi!.Value;
            hayvan.Kilo = kilo;

            try
            {
                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Evcil hayvan bilgileri başarıyla güncellendi.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex, "Evcil hayvan güncellenemedi.");

                ModelState.AddModelError(
                    string.Empty,
                    "Bilgiler güncellenirken bir hata oluştu.");

                return View(model);
            }
        }


        // Evcil hayvan kaydını sil
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await KendiHayvanlarim()
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            bool randevuVar = await _context.Randevular
               .AnyAsync(r => r.EvcilHayvanId == id);

            if (randevuVar)
            {
                TempData["Hata"] =
                    "Randevu geçmişi bulunan evcil hayvan silinemez.";

                return RedirectToAction(nameof(Index));
            }

            bool asiKaydiVar = await _context.AsiKayitlari
                .AnyAsync(a => a.EvcilHayvanId == id);

            bool veterinerYetkisiVar = await _context.VeterinerHastalari
                .AnyAsync(vh => vh.EvcilHayvanId == id);

            if (asiKaydiVar || veterinerYetkisiVar)
            {
                TempData["Hata"] =
                    "Hayvana bağlı aşı kayıtları veya veteriner yetkileri " +
                    "bulunduğundan hayvan silinemez.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.EvcilHayvanlar.Remove(hayvan);

                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Evcil hayvan kaydı başarıyla silindi.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex, "Evcil hayvan silinemedi.");

                TempData["Hata"] =
                    "Hayvana bağlı kayıtlar bulunabilir. " +
                    "Silme işlemi gerçekleştirilemedi.";
            }

            return RedirectToAction(nameof(Index));
        }


    }
}
