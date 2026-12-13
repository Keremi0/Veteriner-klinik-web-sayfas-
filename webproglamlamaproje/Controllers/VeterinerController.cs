
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public VeterinerController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Veterinerin kişisel paneli
        [HttpGet]
        public async Task<IActionResult> Index(
            [FromServices] AsiTakipServisi asiTakipServisi)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            // Yalnızca giriş yapan veterinerin bilgileri
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                    .ThenInclude(k => k.CalismaSaatleri)
                .Include(v => v.VeterinerHizmetleri)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (veteriner == null || !veteriner.AktifMi)
            {
                return Forbid();
            }

            // Veterinerin aşı istatistikleri
            ViewData["AsiIstatistikleri"] =
                await asiTakipServisi
                    .PanelIstatistikleriGetirAsync(
                        User,
                        "Veteriner");

            return View(veteriner);
        }
    }
}
