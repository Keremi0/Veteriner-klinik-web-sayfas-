
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Member")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class AsiTakipController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly AsiTakipServisi _asiTakipServisi;

        public AsiTakipController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            AsiTakipServisi asiTakipServisi)
        {
            _context = context;
            _userManager = userManager;
            _asiTakipServisi = asiTakipServisi;
        }

        // Giriş yapan hayvan sahibini getir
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

        // Kullanıcının kendi hayvanları
        private IQueryable<EvcilHayvan> KendiHayvanlarim()
        {
            var userId = _userManager.GetUserId(User);

            return _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e =>
                    userId != null &&
                    e.HayvanSahibi.UserId == userId);
        }

        // Kullanıcının kendi hayvanlarına ait aşı kayıtları
        private IQueryable<AsiKaydi> KendiAsiKayitlarim()
        {
            var userId = _userManager.GetUserId(User);

            return _context.AsiKayitlari
                .AsNoTracking()
                .Where(a =>
                    userId != null &&
                    a.EvcilHayvan.HayvanSahibi.UserId == userId);
        }

        // Aşı geçmişini listele ve filtrele
        [HttpGet]
        public async Task<IActionResult> Index(
            int? hayvanId,
            string? arama,
            AsiDurum? durum)
        {
            var hayvanSahibi =
                await HayvanSahibiniGetir();

            if (hayvanSahibi == null)
            {
                return RedirectToAction(
                    "ProfilOlustur", "Member");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            // Kullanıcının kendi evcil hayvanları
            var hayvanlar = await KendiHayvanlarim()
                .OrderBy(e => e.Ad)
                .Select(e => new
                {
                    e.EvcilHayvanId,

                    HayvanAdi = e.Ad + " - " + e.Tur
                })
                .ToListAsync();

            // Başka kullanıcıya ait hayvan ID kontrolü
            if (hayvanId.HasValue &&
                !hayvanlar.Any(e =>
                    e.EvcilHayvanId == hayvanId.Value))
            {
                return NotFound();
            }

            IQueryable<AsiKaydi> sorgu =
                KendiAsiKayitlarim()
                    .Include(a => a.EvcilHayvan)
                    .Include(a => a.Veteriner);

            // Genel istatistikler
            ViewData["ToplamAsi"] =
                await sorgu.CountAsync();

            ViewData["AsiliHayvanSayisi"] =
                await sorgu
                    .Select(a => a.EvcilHayvanId)
                    .Distinct()
                    .CountAsync();

            ViewData["ToplamHayvan"] =
                hayvanlar.Count;

            // Hayvana göre filtreleme
            if (hayvanId.HasValue)
            {
                sorgu = sorgu.Where(a =>
                    a.EvcilHayvanId == hayvanId.Value);
            }

            // Aşı veya hayvan adına göre arama
            if (!string.IsNullOrWhiteSpace(arama))
            {
                arama = arama.Trim();

                sorgu = sorgu.Where(a =>
                    a.AsiAdi.Contains(arama) ||
                    a.EvcilHayvan.Ad.Contains(arama));
            }

            ViewData["Hayvanlar"] = new SelectList(
                hayvanlar,
                "EvcilHayvanId",
                "HayvanAdi",
                hayvanId);

            ViewData["Arama"] = arama;

            ViewData["HayvanSahibiAdi"] =
                hayvanSahibi.Ad + " " +
                hayvanSahibi.Soyad;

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

        // Aşı kaydının detaylarını görüntüle
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return BadRequest(
                    "Geçersiz aşı kayıt ID değeri.");
            }

            var kayit = await KendiAsiKayitlarim()
                .Include(a => a.EvcilHayvan)
                .Include(a => a.Veteriner)
                .FirstOrDefaultAsync(a =>
                    a.AsiKaydiId == id.Value);

            if (kayit == null)
            {
                return NotFound(
                    "Aşı kaydı bulunamadı veya " +
                    "erişim yetkiniz yok.");
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var durumlar =
                await _asiTakipServisi.DurumlariGetirAsync(new[] { kayit },bugun);

            ViewData["AsiDurumu"] =
                durumlar[kayit.AsiKaydiId];

            return View(kayit);
        }
    }
}
