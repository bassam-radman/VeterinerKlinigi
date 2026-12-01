
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers
{

    [Authorize(Roles = "Admin")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }

}
