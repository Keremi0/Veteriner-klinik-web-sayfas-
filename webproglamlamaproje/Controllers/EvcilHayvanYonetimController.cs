
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class EvcilHayvanYonetimController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EvcilHayvanYonetimController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Evcil hayvanları listele ve filtrele
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            string? tur,
            int? hayvanSahibiId)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            IQueryable<EvcilHayvan> sorgu =
                _context.EvcilHayvanlar
                    .AsNoTracking()
                    .Include(e => e.HayvanSahibi)
                    .ThenInclude(h => h.User);

            // Genel istatistikler
            ViewData["Toplam"] =
                await sorgu.CountAsync();

            ViewData["KediSayisi"] =
                await sorgu.CountAsync(e =>
                    e.Tur.ToLower() == "kedi");

            ViewData["KopekSayisi"] =
                await sorgu.CountAsync(e =>
                    e.Tur.ToLower() == "köpek");

            // Arama işlemi
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(e =>
                    e.Ad.Contains(arama) ||
                    e.Tur.Contains(arama) ||
                    e.Irk.Contains(arama) ||
                    (e.HayvanSahibi.Ad + " " +
                     e.HayvanSahibi.Soyad).Contains(arama) ||
                    (e.HayvanSahibi.User.Email ?? "")
                        .Contains(arama));
            }

            // Tür filtreleme
            if (!string.IsNullOrWhiteSpace(tur))
            {
                tur = tur.Trim();

                sorgu = sorgu.Where(e =>
                    e.Tur == tur);
            }

            // Hayvan sahibi filtreleme
            if (hayvanSahibiId.HasValue)
            {
                sorgu = sorgu.Where(e =>
                    e.HayvanSahibiId ==
                    hayvanSahibiId.Value);
            }

            // Kayıtlı hayvan türleri
            var turler = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Select(e => e.Tur)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();

            ViewData["Turler"] =
                new SelectList(turler, tur);

            // Hayvan sahibi seçenekleri
            var sahipler = await _context.HayvanSahipleri
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .ThenBy(h => h.Soyad)
                .Select(h => new
                {
                    h.HayvanSahibiId,
                    AdSoyad = h.Ad + " " + h.Soyad
                        + " (" + h.User.Email + ")"
                })
                .ToListAsync();

            ViewData["HayvanSahipleri"] =
                new SelectList(
                    sahipler,
                    "HayvanSahibiId",
                    "AdSoyad",
                    hayvanSahibiId);

            ViewData["Arama"] = arama;

            var hayvanlar = await sorgu
                .OrderBy(e => e.Ad)
                .ThenBy(e => e.EvcilHayvanId)
                .ToListAsync();

            return View(hayvanlar);
        }

        // Evcil hayvan detayları
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Include(e => e.HayvanSahibi)
                .ThenInclude(h => h.User)
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        // Veteriner yetkilendirme sayfası
        [HttpGet]
        public async Task<IActionResult> Veterinerler(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(e =>
                    e.EvcilHayvanId == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            var yetkililer = await _context.VeterinerHastalari
                .AsNoTracking()
                .Include(vh => vh.Veteriner)
                .ThenInclude(v => v.Klinik)
                .Where(vh => vh.EvcilHayvanId == id)
                .ToListAsync();

            var yetkiliIdler = yetkililer
                .Select(vh => vh.VeterinerId)
                .ToList();

            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .Where(v =>
                    v.AktifMi &&
                    !yetkiliIdler.Contains(v.VeterinerId))
                .OrderBy(v => v.Ad)
                .Select(v => new
                {
                    v.VeterinerId,

                    AdSoyad = v.Ad + " " + v.Soyad
                        + " - " + v.Klinik.KlinikAdi
                })
                .ToListAsync();

            ViewData["Yetkililer"] = yetkililer;

            ViewData["Veterinerler"] = new SelectList(
                veterinerler,
                "VeterinerId",
                "AdSoyad");

            ViewData["RandevuYetkilileri"] = await HastaYetkiServisi
                .YetkiliRandevular(_context)
                .Where(r =>
                    r.EvcilHayvanId == id &&
                    r.Veteriner.AktifMi)
                .Select(r =>
                    r.Veteriner.Ad + " " +
                    r.Veteriner.Soyad +
                    " - ID: " + r.VeterinerId)
                .Distinct()
                .OrderBy(ad => ad)
                .ToListAsync();

            return View(hayvan);
        }

        // Veteriner yetkisi verme 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HastaYetkisiVer(
            int id, int veterinerId)
        {
            if (!ModelState.IsValid || id <= 0 || veterinerId <= 0)
            {
                return BadRequest();
            }

            bool hayvanVar = await _context.EvcilHayvanlar
                .AnyAsync(e => e.EvcilHayvanId == id);

            if (!hayvanVar)
            {
                return NotFound();
            }

            bool veterinerVar = await _context.Veterinerler
                .AnyAsync(v =>
                    v.VeterinerId == veterinerId &&
                    v.AktifMi);

            if (!veterinerVar)
            {
                TempData["Hata"] =
                    "Geçerli ve aktif bir veteriner seçiniz.";

                return RedirectToAction(
                    nameof(Veterinerler), new { id });
            }

            bool yetkiVar = await _context.VeterinerHastalari
                .AnyAsync(vh =>
                    vh.VeterinerId == veterinerId &&
                    vh.EvcilHayvanId == id);

            if (yetkiVar)
            {
                TempData["Hata"] =
                    "Veteriner zaten bu hastaya atanmış.";

                return RedirectToAction(
                    nameof(Veterinerler), new { id });
            }

            try
            {
                _context.VeterinerHastalari.Add(
                    new VeterinerHasta
                    {
                        VeterinerId = veterinerId,
                        EvcilHayvanId = id,
                        YetkiTarihi = DateTime.UtcNow
                    });

                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Veterinere hasta yetkisi verildi.";
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] =
                    "Yetki oluşturulamadı. Kayıt değişmiş olabilir.";
            }

            return RedirectToAction(
                nameof(Veterinerler), new { id });
        }

        // Veteriner yetkisi kaldırma
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HastaYetkisiKaldir(
            int id, int veterinerId)
        {
            if (!ModelState.IsValid || id <= 0 || veterinerId <= 0)
            {
                return BadRequest();
            }

            var yetki = await _context.VeterinerHastalari
                .FirstOrDefaultAsync(vh =>
                    vh.EvcilHayvanId == id &&
                    vh.VeterinerId == veterinerId);

            if (yetki == null)
            {
                return NotFound();
            }

            try
            {
                _context.VeterinerHastalari.Remove(yetki);

                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Veterinerin hasta yetkisi kaldırıldı.";
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] =
                    "Hasta yetkisi kaldırılamadı.";
            }

            return RedirectToAction(
                nameof(Veterinerler), new { id });
        }


    }


}
