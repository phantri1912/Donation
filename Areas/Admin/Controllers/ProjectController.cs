using Donation.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Donation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProjectController : Controller
    {
        public readonly Data.GrabTuThienContext db;
        public ProjectController(Data.GrabTuThienContext _context)
        {
            db = _context;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Add()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Add(ProjectVM viewModel)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var organization = db.Organizations.Where(o => o.Name == viewModel.OrganizationName).FirstOrDefault();
                    if (organization == null)
                    {
                        ModelState.AddModelError("", "Tổ chức không tồn tại");
                        return View(viewModel);
                    }
                    var newProject = new Data.Models.Project()
                    {
                        ProjectName = viewModel.ProjectName,
                        Description = viewModel.Description,
                        ProjectType = viewModel.ProjectType,
                        Fund = viewModel.Fund,
                        Image = viewModel.Image,
                        StartTime = viewModel.StartTime,
                        EndTime = viewModel.EndTime,
                        OrganizationId = organization.OrganizationId,
                        Address = viewModel.Address
                    };
                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    return View(viewModel);
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            return View();
        }
    }
}
