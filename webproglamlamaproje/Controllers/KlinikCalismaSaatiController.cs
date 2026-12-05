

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


            // Mevcut klinik çalışma saati
            var eskiKayit = await _context.KlinikCalismaSaatleri
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CalismaSaatiId == klinikcalismasaati.CalismaSaatiId);

            if (eskiKayit == null)
            {
                return NotFound();
            }

            // Klinik veya gün değiştiriliyor mu?
            if (eskiKayit.KlinikId != klinikcalismasaati.KlinikId ||
                eskiKayit.Gun != klinikcalismasaati.Gun)
            {
                bool eskiGundeVeterinerVar =
                    await _context.VeterinerMusaitlikleri.AnyAsync(m =>
                        m.Veteriner.KlinikId == eskiKayit.KlinikId &&
                        m.Gun == eskiKayit.Gun &&
                        !m.IzinliMi);

                if (eskiGundeVeterinerVar)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Bu güne bağlı veteriner çalışma kayıtları bulunduğu için klinik veya gün değiştirilemez.");
                }
            }

            // Yeni klinik saatleriyle uyumsuz veterinerleri kontrol et
            bool uyumsuzVeterinerVar =
                await _context.VeterinerMusaitlikleri.AnyAsync(m =>
                    m.Veteriner.KlinikId == klinikcalismasaati.KlinikId &&
                    m.Gun == klinikcalismasaati.Gun &&
                    !m.IzinliMi &&
                    (klinikcalismasaati.KapaliMi ||
                     m.BaslangicSaati < klinikcalismasaati.AcilisSaati ||
                     m.BitisSaati > klinikcalismasaati.KapanisSaati));

            if (uyumsuzVeterinerVar)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Yeni klinik çalışma saatleri mevcut veteriner çalışma saatleriyle uyumlu değildir.");
            }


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

            bool veterinerCalisiyor =
             await _context.VeterinerMusaitlikleri.AnyAsync(m =>
             m.Veteriner.KlinikId == klinikcalismasaati.KlinikId &&
              m.Gun == klinikcalismasaati.Gun &&
              !m.IzinliMi);

            if (veterinerCalisiyor)
            {
                TempData["Hata"] =
                    "Bu güne ait veteriner çalışma kaydı bulunduğu için klinik çalışma saati silinemez.";

                return RedirectToAction(nameof(Index));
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
