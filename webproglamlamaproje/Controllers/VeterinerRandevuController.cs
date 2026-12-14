using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Models;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Veteriner")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class VeterinerRandevuController : Controller
    {
        private readonly RandevuServisi _randevuServisi;

        public VeterinerRandevuController(
            RandevuServisi randevuServisi)
        {
            _randevuServisi = randevuServisi;
        }

        private IQueryable<Randevu> RandevuSorgusu()
        {
            return _randevuServisi
                .VeterinerRandevulari(User)
                .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e.HayvanSahibi)
                .Include(r => r.Klinik)
                .Include(r => r.Veteriner);
        }

        // Randevuları listele
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            RandevuDurum? durum,
            DateOnly? tarih)
        {
            if (!ModelState.IsValid ||
                tarih == DateOnly.MaxValue)
            {
                return BadRequest();
            }

            var sorgu = RandevuSorgusu();

            // Genel istatistikler
            ViewData["ToplamRandevu"] =
                await sorgu.CountAsync();

            ViewData["BekleyenRandevu"] =
                await sorgu.CountAsync(r =>
                    r.Durum == RandevuDurum.Bekliyor);

            ViewData["OnaylananRandevu"] =
                await sorgu.CountAsync(r =>
                    r.Durum == RandevuDurum.Onaylandi);

            ViewData["TamamlananRandevu"] =
                await sorgu.CountAsync(r =>
                    r.Durum == RandevuDurum.Tamamlandi);

            // Arama
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(r =>
                    r.EvcilHayvan.Ad.Contains(arama) ||
                    r.HizmetAdi.Contains(arama) ||
                    (r.EvcilHayvan.HayvanSahibi.Ad + " " +
                     r.EvcilHayvan.HayvanSahibi.Soyad)
                        .Contains(arama));
            }

            // Durum filtreleme
            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.Durum == durum.Value);
            }

            // Tarih filtreleme
            if (tarih.HasValue)
            {
                var baslangic =
                    tarih.Value.ToDateTime(TimeOnly.MinValue);

                var bitis = baslangic.AddDays(1);

                sorgu = sorgu.Where(r =>
                    r.BaslangicTarihi >= baslangic &&
                    r.BaslangicTarihi < bitis);
            }

            ViewData["Arama"] = arama;

            ViewData["SeciliDurum"] = durum;

            ViewData["Tarih"] =
                tarih?.ToString("yyyy-MM-dd");

            var randevular = await sorgu
                .OrderByDescending(r => r.BaslangicTarihi)
                .ThenByDescending(r => r.RandevuId)
                .ToListAsync();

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

        // Randevu durumunu güncelle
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
                .VeterinerRandevulari(User)
                .AnyAsync(r => r.RandevuId == id);

            if (!kayitVar)
            {
                return NotFound();
            }

            var sonuc = await _randevuServisi
                .RandevuKararAsync(
                    User,
                    "Veteriner",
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
    }
}