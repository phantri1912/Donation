using Donation.Data;
using Microsoft.AspNetCore.Mvc;

namespace Donation.Areas.User.Controllers
{
    [Area("User")]
    [Route("User/[controller]/[action]")]
    public class HomeController : Controller
    {
        private readonly GrabTuThienContext _context;

        public HomeController(GrabTuThienContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var projects = _context.Projects
                .ToList();

            return View(projects);
        }

        public IActionResult Details(int id)
        {
            var project = _context.Projects.Find(id);
            if (project == null) return NotFound();

            return View(project);
        }
    }
}