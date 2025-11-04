using CharityDonation.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CharityDonation.Areas.Project.Controllers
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
            // include để có tên Type/Status/Organization tránh N+1 và để view hiển thị tên thay vì ID
            var projects = await _context.Projects
                .Include(p => p.ProjectType)      // navigation property tên có thể khác trong model của bạn
                .Include(p => p.ProjectStatus)
                .Include(p => p.Organization)
                .ToListAsync();

            return View("~/Areas/Project/Views/Project/Index.cshtml", projects);
        }

        public IActionResult Details(int id)
        {
            var project = _context.Projects
                .Include(p => p.ProjectType)
                .Include(p => p.ProjectStatus)
                .Include(p => p.Organization)
                .FirstOrDefault(p => p.ProjectId == id);

            if (project == null) return NotFound();
            return View("~/Areas/Project/Views/Project/Details.cshtml", project);
        }
        public IActionResult Donate(int id)
        {
            var project = _context.Projects.Find(id);
            if (project == null) return NotFound();
            ViewBag.IsLoggedIn = User.Identity.IsAuthenticated; 
            return View(project);
        }
    }
}
