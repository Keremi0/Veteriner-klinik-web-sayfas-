
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HizmetController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hizmetleri listele
        public async Task<IActionResult> Index()
        {
            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .OrderBy(h => h.Klinik.KlinikAdi)
                .ThenBy(h => h.HizmetAdi)
                .ToListAsync();

            return View(hizmetler);
        }

        // Hizmet detayları
        [HttpGet]
        public async Task<IActionResult> Details(int hizmetid)
        {
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.HizmetId == hizmetid);

            if (hizmet == null)
                return NotFound();

            return View(hizmet);
        }

        // Hizmet ekleme formu
        [HttpGet]
        public IActionResult Create()
        {
            KlinikListesiOlustur();

            return View(new Hizmet());
        }

        // Yeni hizmet oluştur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("HizmetAdi,Aciklama,SureDakika,Ucret,AktifMi,KlinikId")]
            Hizmet hizmet)
        {
            await KlinikDogrula(hizmet.KlinikId);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Hizmetler.Add(hizmet);
                    await _context.SaveChangesAsync();

                    TempData["Basari"] =
                        "Hizmet başarıyla oluşturuldu.";

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Hizmet kaydedilemedi.");
                }
            }

            KlinikListesiOlustur(hizmet.KlinikId);

            return View(hizmet);
        }

        // Hizmet düzenleme formu
        [HttpGet]
        public async Task<IActionResult> Edit(int hizmetid)
        {
            var hizmet = await _context.Hizmetler
                .FindAsync(hizmetid);

            if (hizmet == null)
                return NotFound();

            KlinikListesiOlustur(hizmet.KlinikId);

            return View(hizmet);
        }

        // Hizmet bilgilerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int hizmetid,
            [Bind("HizmetId,HizmetAdi,Aciklama,SureDakika,Ucret,AktifMi,KlinikId")]
            Hizmet hizmet)
        {
            if (hizmetid != hizmet.HizmetId)
                return NotFound();

            var mevcutHizmet = await _context.Hizmetler
                .FindAsync(hizmetid);

            if (mevcutHizmet == null)
                return NotFound();

            await KlinikDogrula(hizmet.KlinikId);

            // Hizmetin klinik değişikliğini kontrol et
            bool uyumsuzVeterinerVar =
                await _context.VeterinerHizmetleri.AnyAsync(vh =>
                    vh.HizmetId == hizmet.HizmetId &&
                    vh.Veteriner.KlinikId != hizmet.KlinikId);

            if (uyumsuzVeterinerVar)
            {
                ModelState.AddModelError(
                    nameof(Hizmet.KlinikId),
                    "Bu hizmet mevcut veteriner atamaları nedeniyle başka bir kliniğe taşınamaz.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    mevcutHizmet.HizmetAdi = hizmet.HizmetAdi;
                    mevcutHizmet.Aciklama = hizmet.Aciklama;
                    mevcutHizmet.SureDakika = hizmet.SureDakika;
                    mevcutHizmet.Ucret = hizmet.Ucret;
                    mevcutHizmet.AktifMi = hizmet.AktifMi;
                    mevcutHizmet.KlinikId = hizmet.KlinikId;

                    await _context.SaveChangesAsync();

                    TempData["Basari"] =
                        "Hizmet başarıyla güncellendi.";

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Hizmet güncellenemedi.");
                }
            }

            KlinikListesiOlustur(hizmet.KlinikId);

            return View(hizmet);
        }

        // Hizmet silme onay sayfası
        [HttpGet]
        public async Task<IActionResult> Delete(int hizmetid)
        {
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.HizmetId == hizmetid);

            if (hizmet == null)
                return NotFound();

            return View(hizmet);
        }

        // Hizmeti sil
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int hizmetid)
        {
            var hizmet = await _context.Hizmetler
                .FindAsync(hizmetid);

            if (hizmet == null)
                return NotFound();



            // Veteriner ilişkisini kontrol et
            bool veterinerVar =
                await _context.VeterinerHizmetleri
                    .AnyAsync(vh => vh.HizmetId == hizmetid);

            if (veterinerVar)
            {
                TempData["Hata"] =
                    "Bu hizmet bir veterinere atanmış olduğu için silinemez.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Hizmet başarıyla silindi.";
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] =
                    "Hizmet silinemedi. İlişkili kayıtları kontrol ediniz.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Klinik seçim listesini oluştur
        private void KlinikListesiOlustur(
            int? seciliKlinikId = null)
        {
            ViewData["KlinikId"] = new SelectList(
                _context.Klinikler
                    .AsNoTracking()
                    .OrderBy(k => k.KlinikAdi),
                "KlinikId",
                "KlinikAdi",
                seciliKlinikId);
        }

        // Klinik ID değerini doğrula
        private async Task KlinikDogrula(int klinikId)
        {
            bool klinikVar = await _context.Klinikler
                .AnyAsync(k => k.KlinikId == klinikId);

            if (!klinikVar)
            {
                ModelState.AddModelError(
                    nameof(Hizmet.KlinikId),
                    "Geçerli bir klinik seçmelisiniz.");
            }
        }
    }
}
