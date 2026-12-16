using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class ApiTestController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ApiTestController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var klinikler = await _context.Klinikler
                .AsNoTracking()
                .OrderBy(k => k.KlinikAdi)
                .ToListAsync();

            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .OrderBy(v => v.Ad)
                .Select(v => new
                {
                    v.VeterinerId,
                    AdSoyad = v.Ad + " " + v.Soyad
                })
                .ToListAsync();

            ViewData["Klinikler"] = new SelectList(
                klinikler,
                "KlinikId",
                "KlinikAdi");

            ViewData["Veterinerler"] = new SelectList(
                veterinerler,
                "VeterinerId",
                "AdSoyad");

            return View();
        }
    }
}