using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace webproglamlamaproje.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
