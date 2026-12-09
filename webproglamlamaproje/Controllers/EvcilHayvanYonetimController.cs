
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    }
}
