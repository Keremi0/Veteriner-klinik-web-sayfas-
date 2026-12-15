using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webproglamlamaproje.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.ViewModels;
using webproglamlamaproje.Models;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Member")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class RandevuController : Controller
    {
        private readonly RandevuServisi _randevuServisi;
        private readonly ApplicationDbContext _context;


        public RandevuController(
             RandevuServisi randevuServisi,
             ApplicationDbContext context)
        {
            _randevuServisi = randevuServisi;
            _context = context;
        }

        private async Task SecimListeleriniOlustur(
               RandevuCreateViewModel model)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e =>
                    userId != null &&
                    e.HayvanSahibi.UserId == userId)
                .OrderBy(e => e.Ad)
                .Select(e => new
                {
                    e.EvcilHayvanId,
                    HayvanAdi = e.Ad + " - " + e.Tur
                })
                .ToListAsync();

            var klinikler = await _context.Klinikler
                .AsNoTracking()
                .Where(k => k.AktifMi)
                .OrderBy(k => k.KlinikAdi)
                .ToListAsync();

            ViewData["Hayvanlar"] = new SelectList(
                hayvanlar,
                "EvcilHayvanId",
                "HayvanAdi",
                model.EvcilHayvanId);

            ViewData["Klinikler"] = new SelectList(
                klinikler,
                "KlinikId",
                "KlinikAdi",
                model.KlinikId);
        }

        // Randevu listesi
        [HttpGet]
        public async Task<IActionResult> Index(
           RandevuDurum? durum,
           int? hayvanId)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var sorgu = _randevuServisi
                .KendiRandevularim(User);

            if (hayvanId.HasValue)
            {
                var userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                bool hayvanYetkili = await _context.EvcilHayvanlar
                    .AnyAsync(e =>
                        e.EvcilHayvanId == hayvanId.Value &&
                        userId != null &&
                        e.HayvanSahibi.UserId == userId);

                if (!hayvanYetkili)
                {
                    return NotFound();
                }

                sorgu = sorgu.Where(r =>
                    r.EvcilHayvanId == hayvanId.Value);
            }

            ViewData["HayvanId"] = hayvanId;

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

            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.Durum == durum.Value);
            }

            ViewData["SeciliDurum"] = durum;

            var randevular = await sorgu
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Klinik)
                .OrderByDescending(r => r.BaslangicTarihi)
                .ToListAsync();

            return View(randevular);
        }

        // Randevu detayları
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var randevu = await _randevuServisi
                .KendiRandevularim(User)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Klinik)
                .Include(r => r.AsiKaydi)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            return View(randevu);
        }

        // Seçilen hizmeti verebilen veterinerler
        [HttpGet]
        public async Task<IActionResult> Veterinerler(
            int klinikId,
            int hizmetId)
        {
            if (!ModelState.IsValid ||
                klinikId <= 0 ||
                hizmetId <= 0)
            {
                return BadRequest();
            }

            var veterinerler =
                await _randevuServisi.VeterinerleriGetirAsync(
                    User,
                    klinikId,
                    hizmetId);

            return Json(veterinerler);
        }

        // Uygun randevu saatlerini getir
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(
            int hayvanId,
            int klinikId,
            int hizmetId,
            int veterinerId,
            DateOnly? tarih,
            int? randevuId= null)
        {
            if (!ModelState.IsValid ||
                !tarih.HasValue ||
                hayvanId <= 0 ||
                klinikId <= 0 ||
                hizmetId <= 0 ||
                veterinerId <= 0)
            {
                return BadRequest(new
                {
                    hata = "Geçersiz randevu bilgileri."
                });
            }

            var sonuc =
                await _randevuServisi.UygunSaatleriGetirAsync(
                    User,
                    hayvanId,
                    klinikId,
                    hizmetId,
                    veterinerId,
                    tarih.Value,
                    randevuId);

            if (!sonuc.Basarili)
            {
                return BadRequest(new
                {
                    hata = sonuc.Hata
                });
            }

            return Json(sonuc.Saatler);
        }

        [HttpGet]
        public async Task<IActionResult> Hizmetler(int klinikId)
        {
            if (!ModelState.IsValid || klinikId <= 0)
            {
                return BadRequest();
            }

            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .Where(h =>
                    h.KlinikId == klinikId &&
                    h.AktifMi &&
                    h.SureDakika > 0 &&
                    h.SureDakika <= 1440 &&
                    h.Ucret >= 0 &&
                    _context.Klinikler.Any(k =>
                        k.KlinikId == klinikId &&
                        k.AktifMi))
                .OrderBy(h => h.HizmetAdi)
                .Select(h => new
                {
                    h.HizmetId,
                    h.HizmetAdi,
                    h.SureDakika,
                    h.Ucret
                })
                .ToListAsync();

            return Json(hizmetler);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new RandevuCreateViewModel
            {
                Tarih = DateOnly.FromDateTime(
                    RandevuServisi.Simdi())
            };

            await SecimListeleriniOlustur(model);

            return View(model);
        }

        // Randevu düzenleme
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var randevu = await _randevuServisi
                .KendiRandevularim(User)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!RandevuServisi.DuzenlenebilirMi(randevu))
            {
                TempData["Hata"] =
                    "Bu randevu düzenlenemez.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            var model = new RandevuCreateViewModel
            {
                EvcilHayvanId = randevu.EvcilHayvanId,

                KlinikId = randevu.KlinikId,

                HizmetId = randevu.HizmetId,

                VeterinerId = randevu.VeterinerId,

                Tarih = DateOnly.FromDateTime(
                    randevu.BaslangicTarihi),

                Saat = TimeOnly.FromDateTime(
                    randevu.BaslangicTarihi),

                Aciklama = randevu.Aciklama,

                RowVersion =
                    Convert.ToBase64String(randevu.RowVersion)
            };

            ViewData["RandevuId"] = id;

            await SecimListeleriniOlustur(model);

            return View( model);
        }

        [HttpGet]
        public async Task<IActionResult> Iptal(int id)
        {
            var randevu = await _randevuServisi
                .KendiRandevularim(User)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Klinik)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!RandevuServisi.IptalEdilebilirMi(randevu))
            {
                TempData["Hata"] =
                    "Bu randevu iptal edilemez.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
             RandevuCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await SecimListeleriniOlustur(model);

                return View(model);
            }

            var talep = new RandevuTalebi
            {
                EvcilHayvanId = model.EvcilHayvanId,
                KlinikId = model.KlinikId,
                HizmetId = model.HizmetId,
                VeterinerId = model.VeterinerId,
                Tarih = model.Tarih!.Value,
                Saat = model.Saat!.Value,
                Aciklama = model.Aciklama
            };

            var sonuc = await _randevuServisi
                .RandevuOlusturAsync(User, talep);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(
                    string.Empty,
                    sonuc.Hata ?? "Randevu oluşturulamadı.");

                await SecimListeleriniOlustur(model);

                return View(model);
            }

            TempData["Basari"] =
                "Randevunuz başarıyla oluşturuldu. " +
                "Veteriner onayı bekleniyor.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
           int id,
           RandevuCreateViewModel model)
        {
            var randevu = await _randevuServisi
                .KendiRandevularim(User)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!RandevuServisi.DuzenlenebilirMi(randevu))
            {
                TempData["Hata"] =
                    "Bu randevu artık düzenlenemez.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }

            if (string.IsNullOrWhiteSpace(model.RowVersion))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Düzenleme ekranını yeniden açınız.");
            }

            if (ModelState.IsValid)
            {
                var talep = new RandevuTalebi
                {
                    EvcilHayvanId = model.EvcilHayvanId,
                    KlinikId = model.KlinikId,
                    HizmetId = model.HizmetId,
                    VeterinerId = model.VeterinerId,
                    Tarih = model.Tarih!.Value,
                    Saat = model.Saat!.Value,
                    Aciklama = model.Aciklama
                };

                var sonuc = await _randevuServisi
                    .RandevuGuncelleAsync(
                        User,
                        id,
                        talep,
                        model.RowVersion);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] =
                        "Randevunuz başarıyla güncellendi.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }

                ModelState.AddModelError(
                    string.Empty,
                    sonuc.Hata ?? "Randevu güncellenemedi.");
            }

            ViewData["RandevuId"] = id;

            await SecimListeleriniOlustur(model);

            return View( model);
        }

        [HttpPost, ActionName("Iptal")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalConfirmed(
           int id,
           bool onay,
           string? rowVersion)
        {
            var randevu = await _randevuServisi
                .KendiRandevularim(User)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid || !onay)
            {
                TempData["Hata"] =
                    "İptal işlemini onaylamanız gerekiyor.";

                return RedirectToAction(
                    nameof(Iptal), new { id });
            }

            var sonuc = await _randevuServisi
                .RandevuIptalEtAsync(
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
                "Randevunuz başarıyla iptal edildi.";

            return RedirectToAction(nameof(Index));
        }
    }
}