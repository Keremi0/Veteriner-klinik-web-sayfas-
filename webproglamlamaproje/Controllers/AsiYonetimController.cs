
using System.Globalization;
using System.Security.Claims;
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
    public class AsiYonetimController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AsiYonetimController> _logger;
        private readonly AsiTakipServisi _asiTakipServisi;

        public AsiYonetimController(
            ApplicationDbContext context,
            ILogger<AsiYonetimController> logger,
            AsiTakipServisi asiTakipServisi)
        {
            _context = context;
            _logger = logger;
            _asiTakipServisi = asiTakipServisi;
        }

        // İlişkili aşı bilgilerini getir
        private IQueryable<AsiKaydi> AsiSorgusu()
        {
            return _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .ThenInclude(e => e.HayvanSahibi)
                .Include(a => a.Veteriner);
        }

        // Aşı kayıtlarını listele ve filtrele
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            int? hayvanId,
            int? hayvanSahibiId,
            int? veterinerId,
            DateOnly? baslangic,
            DateOnly? bitis,
            AsiDurum? durum)
        {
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

            var sorgu = AsiSorgusu();

            // Genel istatistikler
            ViewData["ToplamAsi"] =
                await sorgu.CountAsync();

            ViewData["HastaSayisi"] =
                await sorgu
                    .Select(a => a.EvcilHayvanId)
                    .Distinct()
                    .CountAsync();

            ViewData["VeterinerSayisi"] =
                await sorgu
                    .Select(a => a.VeterinerId)
                    .Distinct()
                    .CountAsync();

            // Arama işlemi
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(a =>
                    a.AsiAdi.Contains(arama) ||
                    a.EvcilHayvan.Ad.Contains(arama) ||
                    (a.EvcilHayvan.HayvanSahibi.Ad + " " +
                     a.EvcilHayvan.HayvanSahibi.Soyad)
                        .Contains(arama) ||
                    (a.Veteriner.Ad + " " +
                     a.Veteriner.Soyad)
                        .Contains(arama));
            }

            // Hayvan filtreleme
            if (hayvanId.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.EvcilHayvanId == hayvanId.Value);
            }

            // Hayvan sahibi filtreleme
            if (hayvanSahibiId.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.EvcilHayvan.HayvanSahibiId ==
                    hayvanSahibiId.Value);
            }

            // Veteriner filtreleme
            if (veterinerId.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.VeterinerId == veterinerId.Value);
            }

            // Tarih filtreleme
            if (baslangic.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.UygulamaTarihi >= baslangic.Value);
            }

            if (bitis.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.UygulamaTarihi <= bitis.Value);
            }

            await FiltreListeleriniOlustur(
                hayvanId,
                hayvanSahibiId,
                veterinerId);

            ViewData["Arama"] = arama;

            ViewData["Baslangic"] =
                baslangic?.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture);

            ViewData["Bitis"] =
                bitis?.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture);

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

        // Filtreleme seçim listeleri
        private async Task FiltreListeleriniOlustur(
            int? hayvanId,
            int? hayvanSahibiId,
            int? veterinerId)
        {
            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .OrderBy(e => e.Ad)
                .Select(e => new
                {
                    e.EvcilHayvanId,

                    HayvanAdi = e.Ad + " - " + e.Tur
                        + " (" + e.HayvanSahibi.Ad
                        + " " + e.HayvanSahibi.Soyad + ")"
                })
                .ToListAsync();

            var sahipler = await _context.HayvanSahipleri
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .ThenBy(h => h.Soyad)
                .Select(h => new
                {
                    h.HayvanSahibiId,

                    AdSoyad = h.Ad + " " + h.Soyad
                })
                .ToListAsync();

            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .OrderBy(v => v.Ad)
                .ThenBy(v => v.Soyad)
                .Select(v => new
                {
                    v.VeterinerId,

                    AdSoyad = v.Ad + " " + v.Soyad
                })
                .ToListAsync();

            ViewData["Hayvanlar"] = new SelectList(
                hayvanlar,
                "EvcilHayvanId",
                "HayvanAdi",
                hayvanId);

            ViewData["HayvanSahipleri"] = new SelectList(
                sahipler,
                "HayvanSahibiId",
                "AdSoyad",
                hayvanSahibiId);

            ViewData["Veterinerler"] = new SelectList(
                veterinerler,
                "VeterinerId",
                "AdSoyad",
                veterinerId);
        }

        // Aşı detaylarını görüntüle
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var kayit = await AsiSorgusu()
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

        // Silme onay ekranı
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var kayit = await AsiSorgusu()
                .FirstOrDefaultAsync(a =>
                    a.AsiKaydiId == id);

            if (kayit == null)
            {
                return NotFound();
            }

            return View(kayit);
        }

        // Hatalı aşı kaydını sil
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id, bool onay)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            if (!onay)
            {
                TempData["Hata"] =
                    "Silme işlemini onaylamanız gerekiyor.";

                return RedirectToAction(
                    nameof(Delete), new { id });
            }

            var kayit = await _context.AsiKayitlari
                .FirstOrDefaultAsync(a =>
                    a.AsiKaydiId == id);

            if (kayit == null)
            {
                return NotFound();
            }

            bool sonrakiDozVar =
              await _context.AsiKayitlari.AnyAsync(a =>
                  a.OncekiAsiKaydiId == id);

            if (sonrakiDozVar)
            {
                TempData["Hata"] =
                    "Bu aşı kaydına bağlı bir sonraki doz bulunduğundan " +
                    "kayıt silinemez.";

                return RedirectToAction(
                    nameof(Delete), new { id });
            }

            if (kayit.RandevuId.HasValue)
            {
                TempData["Hata"] =
                    "Bu aşı bir randevuya bağlı olduğu için silinemez.";

                return RedirectToAction(
                    nameof(Delete), new { id });
            }

            try
            {
                _context.AsiKayitlari.Remove(kayit);

                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Aşı kaydı {AsiKaydiId}, Admin {UserId} tarafından silindi.",
                    id,
                    User.FindFirstValue(ClaimTypes.NameIdentifier));

                TempData["Basari"] =
                    "Aşı kaydı başarıyla silindi.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex, "Aşı kaydı silinemedi.");

                TempData["Hata"] =
                    "Aşı kaydı silinirken bir hata oluştu.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Aşı kaydını önceki plana bağla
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

            var sonuc = await _asiTakipServisi
                .PlanaBaglaAsync(
                    _context.AsiKayitlari,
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
    }
}
