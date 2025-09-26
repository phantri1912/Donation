using CharityDonation.ViewModels;
using CharityDonation.Data.Models;
using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProjectController : Controller
    {
        public readonly GrabTuThienContext db;
        public readonly ProjectBLL projectBLL;
        public readonly ProjectTypeBLL projectTypeBLL;
        public readonly OrganizationBLL organizationBLL;
        public readonly ProjectStatusBLL projectStatusBLL;
        public readonly BuildProjectVM buildProjectVM;
        public ProjectController(GrabTuThienContext _context)
        {
            db = _context;
            projectBLL = new ProjectBLL(db);
            projectTypeBLL = new ProjectTypeBLL(db);
            organizationBLL = new OrganizationBLL(db);
            projectStatusBLL = new ProjectStatusBLL(db);
            buildProjectVM = new BuildProjectVM(projectBLL, projectTypeBLL, organizationBLL, projectStatusBLL);
        }
        public IActionResult Index()
        {
            var model = buildProjectVM.BuildProjectPageVM();
            return View(model);
        }

        [HttpGet]
        public IActionResult Add()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Add(ProjectPageVM viewModel)
        {
            try
            {
                if (viewModel.newProject.ProjectTypeId == 0 || viewModel.newProject.OrganizationId == 0 || viewModel.newProject.ProjectStatusId == 0 ||
                  viewModel.newProject.ProjectName == "")
                {
                    ViewBag.Error = "Vui lòng chọn đầy đủ thông tin";
                }
                var projects = projectBLL.getProjectByName(viewModel.newProject.ProjectName);
                if (projects != null)
                {
                    ViewBag.Error = "Dự án đã tồn tại";
                }
                Project project = new Project()
                {
                    Description = viewModel.newProject.Description,
                    ProjectTypeId = viewModel.newProject.ProjectTypeId,
                    ProjectName = viewModel.newProject.ProjectName,
                    Fund = viewModel.newProject.Fund,
                    Image = viewModel.newProject.Image,
                    StartTime = viewModel.newProject.StartTime,
                    EndTime = viewModel.newProject.EndTime,
                    OrganizationId = viewModel.newProject.OrganizationId,
                    Address = viewModel.newProject.Address,
                    ProjectStatusId = viewModel.newProject.ProjectStatusId,
                    CreatedAt = DateTime.Now,
                };
                projectBLL.AddProject(project);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpPost]
        public IActionResult Search (ProjectPageVM viewModel)
        {
            try
            {
                var projects = projectBLL.GetProjectByType(viewModel.newProject.ProjectName);
                if (projects == null)
                {
                    ViewBag.Error = "Loại này chưa có dự án";
                    return View("Index");
                }
                var model = buildProjectVM.BuildProjectPageVM();
                model.ProjectList = (IEnumerable<ProjectVM>)projects;
                return View("Index", model);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
