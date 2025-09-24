using Microsoft.AspNetCore.Mvc;

namespace Donation.Controllers
{
    public class ProjectController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
