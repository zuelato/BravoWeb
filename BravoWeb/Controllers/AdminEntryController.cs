using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BravoWeb.Controllers
{
    [Authorize]
    public class AdminEntryController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction("Index", "AdminDashboard");
        }
    }
}
