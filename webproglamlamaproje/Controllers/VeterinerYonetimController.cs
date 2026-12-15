
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;
using webproglamlamaproje.ViewModels;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerYonetimController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<VeterinerYonetimController> _logger;

        public VeterinerYonetimController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            ILogger<VeterinerYonetimController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // Identity işlemlerinin sonucunu kontrol et
        private static void IdentityKontrol(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        result.Errors.Select(e => e.Code)));
            }
        }

        // Veterinerleri listele
        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .Include(v => v.User)
                .OrderBy(v => v.Ad)
                .ThenBy(v => v.Soyad)
                .ToListAsync();

            return View(veterinerler);
        }


        // Form için gerekli bilgileri hazırla
        private void MusaitlikFormBilgileri(
            Veteriner veteriner,
            KlinikCalismaSaati? klinikSaati,
            DayOfWeek gun)
        {
            var kultur = new System.Globalization.CultureInfo("tr-TR");

            ViewData["VeterinerAdi"] =
                veteriner.Ad + " " + veteriner.Soyad;

            ViewData["KlinikAdi"] =
                veteriner.Klinik.KlinikAdi;

            ViewData["GunAdi"] =
                kultur.DateTimeFormat.GetDayName(gun);

            ViewData["KlinikSaatleri"] =
                klinikSaati == null
                    ? "Çalışma saati tanımlanmamış"
                    : klinikSaati.KapaliMi
                        ? "Klinik kapalı"
                        : klinikSaati.AcilisSaati.ToString("HH:mm")
                            + " - " +
                          klinikSaati.KapanisSaati.ToString("HH:mm");
        }


        // Veteriner detaylarını görüntüle
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetleri)
                    .ThenInclude(vh => vh.Hizmet)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }


        // Veteriner düzenleme formu
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);

            if (veteriner == null)
            {
                return NotFound();
            }

            var model = new VeterinerEditViewModel
            {
                VeterinerId = veteriner.VeterinerId,
                Ad = veteriner.Ad,
                Soyad = veteriner.Soyad,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                Telefon = veteriner.Telefon,
                Ozgecmis = veteriner.Ozgecmis,
                KlinikId = veteriner.KlinikId,
                AktifMi = veteriner.AktifMi
            };

            KlinikListesiOlustur(model.KlinikId);

            return View(model);
        }

        // Veteriner silme onay sayfası
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }


        // Veterinerin hizmetlerini listele
        [HttpGet]
        public async Task<IActionResult> Hizmetler(int id)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            // Daha önce atanan hizmetler
            var mevcutHizmetler = await _context.VeterinerHizmetleri
                .Where(vh => vh.VeterinerId == id)
                .Select(vh => vh.HizmetId)
                .ToListAsync();

            // Veterinerin kliniğine ait hizmetler
            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .Where(h =>
                    h.KlinikId == veteriner.KlinikId &&
                    (h.AktifMi || mevcutHizmetler.Contains(h.HizmetId)))
                .OrderBy(h => h.HizmetAdi)
                .Select(h => new HizmetSecenekViewModel
                {
                    HizmetId = h.HizmetId,
                    HizmetAdi = h.HizmetAdi,
                    Ucret = h.Ucret,
                    SureDakika = h.SureDakika,
                    AktifMi = h.AktifMi,
                    Secili = mevcutHizmetler.Contains(h.HizmetId)
                })
                .ToListAsync();

            var model = new VeterinerHizmetViewModel
            {
                VeterinerId = veteriner.VeterinerId,
                VeterinerAdi = veteriner.Ad + " " + veteriner.Soyad,
                KlinikAdi = veteriner.Klinik.KlinikAdi,
                Hizmetler = hizmetler
            };

            return View(model);
        }


        // Haftalık çalışma programını listele
        [HttpGet]
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                    .ThenInclude(k => k.CalismaSaatleri)
                .Include(v => v.Musaitlikler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }


        // Müsaitlik düzenleme formu
        [HttpGet]
        public async Task<IActionResult> MusaitlikDuzenle(
            int id, DayOfWeek? gun)
        {
            if (!ModelState.IsValid ||
                gun == null || !Enum.IsDefined(gun.Value))
            {
                return BadRequest();
            }

            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            // Kliniğin ilgili gündeki çalışma saati
            var klinikSaati = await _context.KlinikCalismaSaatleri
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.KlinikId == veteriner.KlinikId &&
                    c.Gun == gun.Value);

            // Veterinerin mevcut müsaitlik kaydı
            var mevcut = await _context.VeterinerMusaitlikleri
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.VeterinerId == id &&
                    m.Gun == gun.Value);

            var model = new VeterinerMusaitlikViewModel
            {
                VeterinerId = id,
                Gun = gun.Value,
                BaslangicSaati = mevcut?.BaslangicSaati
                    ?? klinikSaati?.AcilisSaati,

                BitisSaati = mevcut?.BitisSaati
                    ?? klinikSaati?.KapanisSaati,

                IzinliMi = mevcut?.IzinliMi
                    ?? (klinikSaati == null || klinikSaati.KapaliMi)
            };

            MusaitlikFormBilgileri(veteriner, klinikSaati, gun.Value);

            return View(model);
        }



        // Veteriner kayıt formu
        [HttpGet]
        public IActionResult Create()
        {
            KlinikListesiOlustur();

            return View();
        }

        // Veteriner hesabı oluştur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            VeterinerCreateViewModel model)
        {
            var klinikVar = await _context.Klinikler
                .AnyAsync(k =>
                    k.KlinikId == model.KlinikId &&
                    k.AktifMi);

            if (!klinikVar)
            {
                ModelState.AddModelError(
                    nameof(model.KlinikId),
                    "Geçerli ve aktif bir klinik seçiniz.");
            }

            if (!ModelState.IsValid)
            {
                KlinikListesiOlustur(model.KlinikId);
                return View(model);
            }

            var mevcutKullanici = await _userManager
                .FindByEmailAsync(model.Email.Trim());

            if (mevcutKullanici != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "Bu e-posta adresi zaten kullanılmaktadır.");

                KlinikListesiOlustur(model.KlinikId);
                return View(model);
            }

            // Hesap ve profil birlikte kaydedilir
            await using (var transaction =
                await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var user = new IdentityUser
                    {
                        UserName = model.Email.Trim(),
                        Email = model.Email.Trim(),
                        EmailConfirmed = true,
                        PhoneNumber = model.Telefon
                    };

                    var result = await _userManager
                        .CreateAsync(user, model.Password);

                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError(
                                string.Empty, error.Description);
                        }
                    }
                    else
                    {
                        // Veteriner rolünü ata
                        var roleResult = await _userManager
                            .AddToRoleAsync(user, "Veteriner");

                        if (!roleResult.Succeeded)
                        {
                            foreach (var error in roleResult.Errors)
                            {
                                ModelState.AddModelError(
                                    string.Empty, error.Description);
                            }
                        }
                        else
                        {
                            // Veteriner profilini oluştur
                            var veteriner = new Veteriner
                            {
                                Ad = model.Ad,
                                Soyad = model.Soyad,
                                UzmanlikAlani = model.UzmanlikAlani,
                                Telefon = model.Telefon,
                                Ozgecmis = model.Ozgecmis,
                                KlinikId = model.KlinikId,
                                UserId = user.Id,
                                AktifMi = true
                            };

                            _context.Veterinerler.Add(veteriner);

                            await _context.SaveChangesAsync();

                            await transaction.CommitAsync();

                            TempData["Basari"] =
                                "Veteriner hesabı başarıyla oluşturuldu.";

                            return RedirectToAction(nameof(Index));
                        }
                    }

                    await transaction.RollbackAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();

                    _logger.LogError(
                        ex, "Veteriner hesabı oluşturulamadı.");

                    ModelState.AddModelError(
                        string.Empty,
                        "Veteriner oluşturulurken bir hata meydana geldi.");
                }
            }

            KlinikListesiOlustur(model.KlinikId);

            return View(model);
        }

        // Veteriner bilgilerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, VeterinerEditViewModel model)
        {
            if (id != model.VeterinerId)
            {
                return NotFound();
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            // Klinik kontrolü
            bool klinikVar = await _context.Klinikler.AnyAsync(k =>
                k.KlinikId == model.KlinikId && k.AktifMi);

            if (!klinikVar)
            {
                ModelState.AddModelError(
                    nameof(model.KlinikId),
                    "Geçerli ve aktif bir klinik seçiniz.");
            }

            // Klinik değişikliği kontrolü
            if (veteriner.KlinikId != model.KlinikId)
            {
                bool hizmetVar = await _context.VeterinerHizmetleri
                    .AnyAsync(x => x.VeterinerId == id);

                bool musaitlikVar = await _context.VeterinerMusaitlikleri
                    .AnyAsync(x => x.VeterinerId == id);

                if (hizmetVar || musaitlikVar)
                {
                    ModelState.AddModelError(
                        nameof(model.KlinikId),
                        "Klinik değiştirmeden önce hizmet ve müsaitlik kayıtlarını kaldırınız.");
                }
            }

            if (!ModelState.IsValid)
            {
                KlinikListesiOlustur(model.KlinikId);
                return View(model);
            }

            var user = veteriner.User;

            var roller = await _userManager.GetRolesAsync(user);

            if (roller.Count != 1 || !roller.Contains("Veteriner"))
            {
                return Forbid();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Telefon bilgisini Identity ile eşitle
                if (user.PhoneNumber != model.Telefon)
                {
                    IdentityKontrol(await _userManager
                        .SetPhoneNumberAsync(user, model.Telefon));
                }

                // Hesabın aktiflik durumu değiştiyse
                if (veteriner.AktifMi != model.AktifMi)
                {
                    IdentityKontrol(await _userManager
                        .SetLockoutEnabledAsync(user, true));

                    if (model.AktifMi)
                    {
                        IdentityKontrol(await _userManager
                            .SetLockoutEndDateAsync(user, null));

                        IdentityKontrol(await _userManager
                            .ResetAccessFailedCountAsync(user));
                    }
                    else
                    {
                        IdentityKontrol(await _userManager
                            .SetLockoutEndDateAsync(
                                user, DateTimeOffset.MaxValue));
                    }

                    IdentityKontrol(await _userManager
                        .UpdateSecurityStampAsync(user));
                }

                veteriner.Ad = model.Ad;
                veteriner.Soyad = model.Soyad;
                veteriner.UzmanlikAlani = model.UzmanlikAlani;
                veteriner.Telefon = model.Telefon;
                veteriner.Ozgecmis = model.Ozgecmis;
                veteriner.KlinikId = model.KlinikId;
                veteriner.AktifMi = model.AktifMi;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Basari"] =
                    "Veteriner bilgileri başarıyla güncellendi.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(ex,
                    "Veteriner güncelleme işlemi başarısız.");

                TempData["Hata"] = "Veteriner güncellenemedi.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Veteriner hesabını ve profilini sil
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            bool randevuVar = await _context.Randevular
               .AnyAsync(r => r.VeterinerId == id);

            if (randevuVar)
            {
                TempData["Hata"] =
                    "Randevu geçmişi bulunan veteriner silinemez. " +
                    "Bunun yerine veterineri pasif duruma getirebilirsiniz.";

                return RedirectToAction(nameof(Index));
            }

            bool hizmetVar = await _context.VeterinerHizmetleri
                .AnyAsync(x => x.VeterinerId == id);

            bool musaitlikVar = await _context.VeterinerMusaitlikleri
                .AnyAsync(x => x.VeterinerId == id);

            if (hizmetVar || musaitlikVar)
            {
                TempData["Hata"] =
                    "Veterinere bağlı hizmet veya müsaitlik kaydı bulunduğu için silinemez.";

                return RedirectToAction(nameof(Index));
            }

            bool asiKaydiVar = await _context.AsiKayitlari
                .AnyAsync(a => a.VeterinerId == id);

            bool hastaYetkisiVar = await _context.VeterinerHastalari
                .AnyAsync(vh => vh.VeterinerId == id);

            if (asiKaydiVar || hastaYetkisiVar)
            {
                TempData["Hata"] =
                    "Veterinere bağlı aşı kayıtları veya hasta yetkileri " +
                    "bulunduğundan veteriner silinemez.";

                return RedirectToAction(nameof(Index));
            }

            var user = veteriner.User;

            var roller = await _userManager.GetRolesAsync(user);

            if (roller.Count != 1 || !roller.Contains("Veteriner"))
            {
                return Forbid();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Önce veteriner profilini sil
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();

                // Ardından Identity hesabını sil
                IdentityKontrol(
                    await _userManager.DeleteAsync(user));

                await transaction.CommitAsync();

                TempData["Basari"] =
                    "Veteriner hesabı başarıyla silindi.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(ex,
                    "Veteriner silme işlemi başarısız.");

                TempData["Hata"] =
                    "Veteriner silinemedi. İlişkili kayıtları kontrol ediniz.";
            }

            return RedirectToAction(nameof(Index));
        }


        // Veterinerin hizmetlerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Hizmetler(
            int id, List<int>? seciliHizmetIds)
        {
            var veteriner = await _context.Veterinerler
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            // Tekrarlanan ID değerlerini kaldır
            var seciliIds = (seciliHizmetIds ?? new List<int>())
                .ToHashSet();

            // Mevcut hizmet kayıtları
            var mevcutHizmetler = await _context.VeterinerHizmetleri
                .Where(vh => vh.VeterinerId == id)
                .ToListAsync();

            var mevcutIds = mevcutHizmetler
                .Select(vh => vh.HizmetId)
                .ToList();

            // Atanmasına izin verilen hizmetler
            var gecerliIds = await _context.Hizmetler
                .Where(h =>
                    h.KlinikId == veteriner.KlinikId &&
                    (h.AktifMi || mevcutIds.Contains(h.HizmetId)))
                .Select(h => h.HizmetId)
                .ToListAsync();

            // Geçersiz hizmet seçimini engelle
            if (!ModelState.IsValid ||
                seciliIds.Any(h => !gecerliIds.Contains(h)))
            {
                TempData["Hata"] =
                    "Geçersiz veya farklı bir kliniğe ait hizmet seçildi.";

                return RedirectToAction(nameof(Hizmetler),
                    new { id });
            }

            // Seçimi kaldırılan hizmetler
            var silinecekHizmetler = mevcutHizmetler
                .Where(vh => !seciliIds.Contains(vh.HizmetId))
                .ToList();

            _context.VeterinerHizmetleri
                .RemoveRange(silinecekHizmetler);

            // Yeni seçilen hizmetler
            var eklenecekHizmetler = seciliIds
                .Where(hizmetId => !mevcutIds.Contains(hizmetId))
                .Select(hizmetId => new VeterinerHizmet
                {
                    VeterinerId = id,
                    HizmetId = hizmetId
                })
                .ToList();

            _context.VeterinerHizmetleri
                .AddRange(eklenecekHizmetler);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Veteriner hizmetleri başarıyla güncellendi.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex,
                    "Veteriner hizmetleri güncellenemedi.");

                TempData["Hata"] =
                    "Hizmetler güncellenirken bir hata oluştu.";
            }

            return RedirectToAction(nameof(Hizmetler),
                new { id });
        }


        // Müsaitlik saatlerini kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikDuzenle(
            int id, VeterinerMusaitlikViewModel model)
        {
            if (id != model.VeterinerId)
            {
                return NotFound();
            }

            if (model.Gun == null ||
                !Enum.IsDefined(model.Gun.Value))
            {
                return BadRequest();
            }

            var gun = model.Gun.Value;

            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.VeterinerId == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            var klinikSaati = await _context.KlinikCalismaSaatleri
                .FirstOrDefaultAsync(c =>
                    c.KlinikId == veteriner.KlinikId &&
                    c.Gun == gun);

            // İzinli değilse saatleri doğrula
            if (!model.IzinliMi)
            {
                if (!veteriner.Klinik.AktifMi)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Pasif klinik için çalışma saati tanımlanamaz.");
                }

                if (klinikSaati == null || klinikSaati.KapaliMi)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Klinik bu gün açık değildir.");
                }

                if (model.BaslangicSaati == null)
                {
                    ModelState.AddModelError(
                        nameof(model.BaslangicSaati),
                        "Başlangıç saati zorunludur.");
                }

                if (model.BitisSaati == null)
                {
                    ModelState.AddModelError(
                        nameof(model.BitisSaati),
                        "Bitiş saati zorunludur.");
                }

                if (model.BaslangicSaati.HasValue &&
                    model.BitisSaati.HasValue)
                {
                    if (model.BitisSaati.Value <=
                        model.BaslangicSaati.Value)
                    {
                        ModelState.AddModelError(
                            nameof(model.BitisSaati),
                            "Bitiş saati başlangıç saatinden sonra olmalıdır.");
                    }

                    if (klinikSaati != null &&
                        !klinikSaati.KapaliMi)
                    {
                        if (model.BaslangicSaati.Value <
                            klinikSaati.AcilisSaati)
                        {
                            ModelState.AddModelError(
                                nameof(model.BaslangicSaati),
                                "Başlangıç saati klinik açılışından önce olamaz.");
                        }

                        if (model.BitisSaati.Value >
                            klinikSaati.KapanisSaati)
                        {
                            ModelState.AddModelError(
                                nameof(model.BitisSaati),
                                "Bitiş saati klinik kapanışından sonra olamaz.");
                        }
                    }
                }
            }

            MusaitlikFormBilgileri(veteriner, klinikSaati, gun);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Mevcut kaydı kontrol et
            var musaitlik = await _context.VeterinerMusaitlikleri
                .FirstOrDefaultAsync(m =>
                    m.VeterinerId == id &&
                    m.Gun == gun);

            if (musaitlik == null)
            {
                musaitlik = new VeterinerMusaitlik
                {
                    VeterinerId = id,
                    Gun = gun
                };

                _context.VeterinerMusaitlikleri.Add(musaitlik);
            }

            musaitlik.IzinliMi = model.IzinliMi;

            musaitlik.BaslangicSaati = model.IzinliMi
                ? TimeOnly.MinValue
                : model.BaslangicSaati!.Value;

            musaitlik.BitisSaati = model.IzinliMi
                ? TimeOnly.MinValue
                : model.BitisSaati!.Value;

            try
            {
                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Müsaitlik bilgileri başarıyla kaydedildi.";

                return RedirectToAction(nameof(Musaitlikler),
                    new { id });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex,
                    "Veteriner müsaitlik kaydı oluşturulamadı.");

                ModelState.AddModelError(
                    string.Empty,
                    "Müsaitlik bilgileri kaydedilemedi.");

                return View(model);
            }
        }


        // Müsaitlik kaydını sil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(
            int id, DayOfWeek? gun)
        {
            if (!ModelState.IsValid ||
                gun == null || !Enum.IsDefined(gun.Value))
            {
                return BadRequest();
            }

            var musaitlik = await _context.VeterinerMusaitlikleri
                .FirstOrDefaultAsync(m =>
                    m.VeterinerId == id &&
                    m.Gun == gun.Value);

            if (musaitlik == null)
            {
                return NotFound();
            }

            try
            {
                _context.VeterinerMusaitlikleri.Remove(musaitlik);

                await _context.SaveChangesAsync();

                TempData["Basari"] =
                    "Müsaitlik kaydı başarıyla silindi.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex,
                    "Müsaitlik kaydı silinemedi.");

                TempData["Hata"] =
                    "Müsaitlik kaydı silinemedi.";
            }

            return RedirectToAction(nameof(Musaitlikler),
                new { id });
        }




        // Aktif klinikleri listele
        private void KlinikListesiOlustur(
            int? seciliKlinikId = null)
        {
            ViewData["KlinikId"] = new SelectList(
                _context.Klinikler
                    .AsNoTracking()
                    .Where(k => k.AktifMi)
                    .OrderBy(k => k.KlinikAdi),
                "KlinikId",
                "KlinikAdi",
                seciliKlinikId);
        }
    }
}
