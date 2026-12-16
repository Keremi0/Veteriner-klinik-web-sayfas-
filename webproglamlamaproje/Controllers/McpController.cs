using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Member")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class McpController : Controller
    {
        private readonly UserManager<IdentityUser>
            _userManager;

        private readonly SignInManager<IdentityUser>
            _signInManager;

        private readonly ApplicationDbContext _context;

        public McpController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TokenOlustur()
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (!await _userManager
                .IsInRoleAsync(user, "Member"))
            {
                return Forbid();
            }

            if (await _userManager
                .IsLockedOutAsync(user))
            {
                return Forbid();
            }

            bool profilVar = await _context
                .HayvanSahipleri
                .AnyAsync(h => h.UserId == user.Id);

            if (!profilVar)
            {
                return Forbid();
            }

            var principal = await _signInManager
                .CreateUserPrincipalAsync(user);

            return SignIn(principal, "McpBearer");
        }
    }
}