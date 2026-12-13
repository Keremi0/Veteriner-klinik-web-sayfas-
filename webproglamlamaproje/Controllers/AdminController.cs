using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {


        

        [HttpGet]
        public async Task<IActionResult> Index(
             [FromServices] AsiTakipServisi asiTakipServisi)
        {
            ViewData["AsiIstatistikleri"] =
                await asiTakipServisi
                    .PanelIstatistikleriGetirAsync(
                        User,
                        "Admin");

            return View();
        }
    }
}
