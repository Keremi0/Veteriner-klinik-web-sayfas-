
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;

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
        public async Task<IActionResult> Index()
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

            return View(veteriner);
        }
    }
}
