using Microsoft.AspNetCore.Mvc;

namespace CharityDonation.Controllers
{
    public class ProjectController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
