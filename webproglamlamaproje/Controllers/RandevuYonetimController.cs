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
    public class RandevuYonetimController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RandevuServisi _randevuServisi;

        public RandevuYonetimController(
            ApplicationDbContext context,
            RandevuServisi randevuServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
        }

        // Ortak randevu sorgusu
        private IQueryable<Randevu> RandevuSorgusu()
        {
            return _randevuServisi
                .AdminRandevulari(User)
                .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e.HayvanSahibi)
                .Include(r => r.Veteriner)
                .Include(r => r.Klinik)
                .Include(r => r.AsiKaydi);
        }

        // Filtreleme seçim listeleri
        private async Task FiltreListeleriniOlustur(
            int? klinikId,
            int? veterinerId,
            int? hayvanSahibiId,
            int? hizmetId)
        {
            var klinikler = await _context.Klinikler
                .AsNoTracking()
                .OrderBy(k => k.KlinikAdi)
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

            var hayvanSahipleri =
                await _context.HayvanSahipleri
                    .AsNoTracking()
                    .OrderBy(h => h.Ad)
                    .ThenBy(h => h.Soyad)
                    .Select(h => new
                    {
                        h.HayvanSahibiId,
                        AdSoyad = h.Ad + " " + h.Soyad
                    })
                    .ToListAsync();

            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.HizmetAdi)
                .Select(h => new
                {
                    h.HizmetId,

                    HizmetAdi = h.HizmetAdi +
                        " - ID: " + h.HizmetId
                })
                .ToListAsync();

            ViewData["Klinikler"] = new SelectList(
                klinikler,
                "KlinikId",
                "KlinikAdi",
                klinikId);

            ViewData["Veterinerler"] = new SelectList(
                veterinerler,
                "VeterinerId",
                "AdSoyad",
                veterinerId);

            ViewData["HayvanSahipleri"] = new SelectList(
                hayvanSahipleri,
                "HayvanSahibiId",
                "AdSoyad",
                hayvanSahibiId);

            ViewData["Hizmetler"] = new SelectList(
                hizmetler,
                "HizmetId",
                "HizmetAdi",
                hizmetId);
        }

        // Randevu listeleme ve filtreleme
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            int? klinikId,
            int? veterinerId,
            int? hayvanSahibiId,
            int? hizmetId,
            RandevuDurum? durum,
            DateOnly? baslangic,
            DateOnly? bitis)
        {
            if (!ModelState.IsValid ||
                bitis == DateOnly.MaxValue)
            {
                return BadRequest();
            }

            if (durum.HasValue &&
                !Enum.IsDefined(durum.Value))
            {
                return BadRequest();
            }

            if (baslangic.HasValue &&
                bitis.HasValue &&
                baslangic.Value > bitis.Value)
            {
                return BadRequest(
                    "Başlangıç tarihi bitiş tarihinden sonra olamaz.");
            }

            var sorgu = RandevuSorgusu();

            // Arama
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(r =>
                    r.EvcilHayvan.Ad.Contains(arama) ||

                    r.HizmetAdi.Contains(arama) ||

                    r.Klinik.KlinikAdi.Contains(arama) ||

                    (r.Veteriner.Ad + " " +
                     r.Veteriner.Soyad).Contains(arama) ||

                    (r.EvcilHayvan.HayvanSahibi.Ad + " " +
                     r.EvcilHayvan.HayvanSahibi.Soyad)
                        .Contains(arama));
            }

            // Klinik filtreleme
            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.KlinikId == klinikId.Value);
            }

            // Veteriner filtreleme
            if (veterinerId.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.VeterinerId == veterinerId.Value);
            }

            // Hayvan sahibi filtreleme
            if (hayvanSahibiId.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.EvcilHayvan.HayvanSahibiId ==
                    hayvanSahibiId.Value);
            }

            // Hizmet filtreleme
            if (hizmetId.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.HizmetId == hizmetId.Value);
            }

            // Durum filtreleme
            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.Durum == durum.Value);
            }

            // Başlangıç tarihi
            if (baslangic.HasValue)
            {
                var ilkTarih = baslangic.Value
                    .ToDateTime(TimeOnly.MinValue);

                sorgu = sorgu.Where(r =>
                    r.BaslangicTarihi >= ilkTarih);
            }

            // Bitiş tarihi
            if (bitis.HasValue)
            {
                var sonTarih = bitis.Value
                    .AddDays(1)
                    .ToDateTime(TimeOnly.MinValue);

                sorgu = sorgu.Where(r =>
                    r.BaslangicTarihi < sonTarih);
            }

            // Filtrelenmiş randevular
            var randevular = await sorgu
                .OrderByDescending(r => r.BaslangicTarihi)
                .ThenByDescending(r => r.RandevuId)
                .ToListAsync();

            // İstatistikler
            ViewData["ToplamRandevu"] =
                randevular.Count;

            ViewData["BekleyenRandevu"] =
                randevular.Count(r =>
                    r.Durum == RandevuDurum.Bekliyor);

            ViewData["OnaylananRandevu"] =
                randevular.Count(r =>
                    r.Durum == RandevuDurum.Onaylandi);

            ViewData["TamamlananRandevu"] =
                randevular.Count(r =>
                    r.Durum == RandevuDurum.Tamamlandi);

            ViewData["TamamlananHizmetTutari"] =
                randevular
                    .Where(r =>
                        r.Durum == RandevuDurum.Tamamlandi)
                    .Sum(r => r.Ucret);

            await FiltreListeleriniOlustur(
                klinikId,
                veterinerId,
                hayvanSahibiId,
                hizmetId);

            ViewData["Arama"] = arama;

            ViewData["SeciliDurum"] = durum;

            ViewData["Baslangic"] =
                baslangic?.ToString("yyyy-MM-dd");

            ViewData["Bitis"] =
                bitis?.ToString("yyyy-MM-dd");

            return View(randevular);
        }

        // Randevu detayları
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var randevu = await RandevuSorgusu()
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            return View(randevu);
        }

        // Onay, ret ve iptal işlemleri
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KararVer(
            int id,
            RandevuDurum? yeniDurum,
            string? neden,
            string? rowVersion)
        {
            if (!ModelState.IsValid ||
                id <= 0 ||
                !yeniDurum.HasValue)
            {
                return BadRequest();
            }

            bool kayitVar = await _randevuServisi
                .AdminRandevulari(User)
                .AnyAsync(r => r.RandevuId == id);

            if (!kayitVar)
            {
                return NotFound();
            }

            var sonuc = await _randevuServisi
                .RandevuKararAsync(
                    User,
                    "Admin",
                    id,
                    yeniDurum.Value,
                    neden,
                    rowVersion);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Hata;
            }
            else
            {
                TempData["Basari"] =
                    yeniDurum.Value switch
                    {
                        RandevuDurum.Onaylandi =>
                            "Randevu başarıyla onaylandı.",

                        RandevuDurum.Reddedildi =>
                            "Randevu başarıyla reddedildi.",

                        RandevuDurum.IptalEdildi =>
                            "Randevu başarıyla iptal edildi.",

                        _ => "İşlem tamamlandı."
                    };
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }

        // Silme ekranı
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var randevu = await RandevuSorgusu()
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!RandevuServisi.AdminSilinebilirMi(randevu))
            {
                TempData["Hata"] =
                    "Bu randevu silinemez.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            return View(randevu);
        }

        // Silme işlemi
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(
            int id,
            bool onay,
            string? rowVersion)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            bool kayitVar = await _randevuServisi
                .AdminRandevulari(User)
                .AnyAsync(r => r.RandevuId == id);

            if (!kayitVar)
            {
                return NotFound();
            }

            if (!onay)
            {
                TempData["Hata"] =
                    "Silme işlemini onaylamanız gerekiyor.";

                return RedirectToAction(
                    nameof(Delete), new { id });
            }

            var sonuc = await _randevuServisi
                .AdminRandevuSilAsync(
                    User,
                    id,
                    rowVersion);

            if (!sonuc.Basarili)
            {
                TempData["Hata"] = sonuc.Hata;

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            TempData["Basari"] =
                "Randevu başarıyla silindi.";

            return RedirectToAction(nameof(Index));
        }
    }
}