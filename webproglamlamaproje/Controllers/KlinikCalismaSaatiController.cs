

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Models;
using webproglamlamaproje.Data;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikCalismaSaatiController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KlinikCalismaSaatiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Listeleme
        public async Task<IActionResult> Index()
        {
            var saatler = _context.KlinikCalismaSaatleri
                .Include(x => x.Klinik)
                .OrderBy(x => x.Klinik.KlinikAdi)
                .ThenBy(x => ((int)x.Gun + 6) % 7);

            return View(await saatler.ToListAsync());
        }

        // GET: Detaylar
        public async Task<IActionResult> Details(int? calismasaatiid)
        {
            if (calismasaatiid == null)
            {
                return NotFound();
            }

            var klinikcalismasaati = await _context.KlinikCalismaSaatleri
                .Include(x => x.Klinik)
                .FirstOrDefaultAsync(
                    m => m.CalismaSaatiId == calismasaatiid);

            if (klinikcalismasaati == null)
            {
                return NotFound();
            }

            return View(klinikcalismasaati);
        }

        // GET: Yeni çalışma saati
        public IActionResult Create()
        {
            KlinikListesiOlustur();

            return View();
        }

        // POST: Yeni çalışma saati
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Gun,AcilisSaati,KapanisSaati,KapaliMi,KlinikId")]
            KlinikCalismaSaati klinikcalismasaati)
        {
            await KaydiDogrula(klinikcalismasaati);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(klinikcalismasaati);
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Çalışma saati kaydedilemedi. Klinik ve gün bilgilerini kontrol ediniz.");
                }
            }

            KlinikListesiOlustur(klinikcalismasaati.KlinikId);

            return View(klinikcalismasaati);
        }

        // GET: Düzenleme
        public async Task<IActionResult> Edit(int? calismasaatiid)
        {
            if (calismasaatiid == null)
            {
                return NotFound();
            }

            var klinikcalismasaati =
                await _context.KlinikCalismaSaatleri
                    .FindAsync(calismasaatiid);

            if (klinikcalismasaati == null)
            {
                return NotFound();
            }

            KlinikListesiOlustur(klinikcalismasaati.KlinikId);

            return View(klinikcalismasaati);
        }

        // POST: Düzenleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? calismasaatiid,
            [Bind("CalismaSaatiId,Gun,AcilisSaati,KapanisSaati,KapaliMi,KlinikId")]
            KlinikCalismaSaati klinikcalismasaati)
        {
            if (calismasaatiid != klinikcalismasaati.CalismaSaatiId)
            {
                return NotFound();
            }

            await KaydiDogrula(klinikcalismasaati);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(klinikcalismasaati);
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!KlinikCalismaSaatiExists(
                        klinikcalismasaati.CalismaSaatiId))
                    {
                        return NotFound();
                    }

                    ModelState.AddModelError(
                        string.Empty,
                        "Kayıt başka bir işlem tarafından değiştirilmiş olabilir.");
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Çalışma saati güncellenemedi.");
                }
            }

            KlinikListesiOlustur(klinikcalismasaati.KlinikId);

            return View(klinikcalismasaati);
        }

        // GET: Silme
        public async Task<IActionResult> Delete(int? calismasaatiid)
        {
            if (calismasaatiid == null)
            {
                return NotFound();
            }

            var klinikcalismasaati = await _context.KlinikCalismaSaatleri
                .Include(x => x.Klinik)
                .FirstOrDefaultAsync(
                    m => m.CalismaSaatiId == calismasaatiid);

            if (klinikcalismasaati == null)
            {
                return NotFound();
            }

            return View(klinikcalismasaati);
        }

        // POST: Silme
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int? calismasaatiid)
        {
            var klinikcalismasaati =
                await _context.KlinikCalismaSaatleri
                    .FindAsync(calismasaatiid);

            if (klinikcalismasaati == null)
            {
                return NotFound();
            }

            _context.KlinikCalismaSaatleri.Remove(klinikcalismasaati);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Klinik seçim listesini oluşturma
        private void KlinikListesiOlustur(int? seciliKlinikId = null)
        {
            ViewData["KlinikId"] = new SelectList(
                _context.Klinikler.OrderBy(x => x.KlinikAdi),
                "KlinikId",
                "KlinikAdi",
                seciliKlinikId);
        }

        // Klinik ve mükerrer gün doğrulaması
        private async Task KaydiDogrula(
            KlinikCalismaSaati klinikcalismasaati)
        {
            bool klinikVar = await _context.Klinikler
                .AnyAsync(x =>
                    x.KlinikId == klinikcalismasaati.KlinikId);

            if (!klinikVar)
            {
                ModelState.AddModelError(
                    nameof(KlinikCalismaSaati.KlinikId),
                    "Geçerli bir klinik seçmelisiniz.");
            }

            bool kayitVar = await _context.KlinikCalismaSaatleri
                .AnyAsync(x =>
                    x.KlinikId == klinikcalismasaati.KlinikId &&
                    x.Gun == klinikcalismasaati.Gun &&
                    x.CalismaSaatiId != klinikcalismasaati.CalismaSaatiId);

            if (kayitVar)
            {
                ModelState.AddModelError(
                    nameof(KlinikCalismaSaati.Gun),
                    "Bu klinik için seçilen güne ait çalışma saati zaten mevcut.");
            }
        }

        // Kayıt varlık kontrolü
        private bool KlinikCalismaSaatiExists(int? calismasaatiid)
        {
            return _context.KlinikCalismaSaatleri
                .Any(e => e.CalismaSaatiId == calismasaatiid);
        }
    }
}
