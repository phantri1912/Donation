using Donation.Data;
using Donation.Models;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Donation.Areas.Project.Controllers
{
    [Area("Project")]
    [Route("Project/[controller]/[action]")]
    public class ProjectController : Controller
    {
        private readonly GrabTuThienContext _context;

        public ProjectController(GrabTuThienContext context)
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
            return View("~/Areas/Project/Views/Project/Details.cshtml", project);
        }
        // GET: /Project/Projects/Donate/5
        public IActionResult Donate(int id)
        {
            var project = _context.Projects.Find(id);
            if (project == null) return NotFound();

            ViewBag.IsLoggedIn = User.Identity.IsAuthenticated;

            return View(project);
        }

    }
}
