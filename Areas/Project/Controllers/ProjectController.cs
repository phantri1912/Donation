using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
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

        public async Task<IActionResult> Index()
        {
            var projects = await _context.Projects.ToListAsync();
            return View("~/Areas/Project/Views/Project/Index.cshtml", projects);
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
