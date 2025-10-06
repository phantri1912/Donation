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
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await buildProjectVM.BuildProjectPageVM();
            return View(model);
        }

        [HttpGet]
        public IActionResult AddProject()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> AddProjectAsync(ProjectPageVM viewModel)
        {
            try
            {
                if (viewModel.newProject == null ||
                    viewModel.newProject.ProjectTypeId == 0 ||
                    viewModel.newProject.OrganizationId == 0 ||
                    viewModel.newProject.ProjectStatusId == 0 ||
                    string.IsNullOrWhiteSpace(viewModel.newProject.ProjectName))
                {
                    ViewBag.Error = "Vui lòng chọn đầy đủ thông tin";
                    return View(viewModel); // Return the view with the current model to show the error
                }

                var projects = await projectBLL.getProjectByNameAsync(viewModel.newProject.ProjectName);
                if (projects != null)
                {
                    ViewBag.Error = "Dự án đã tồn tại";
                    return View(viewModel); // Return the view with the current model to show the error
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

                await projectBLL.AddProjectAsync(project);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
        [HttpGet]
        public IActionResult DeleteProject()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> DeleteProjectAsync(int projectId)
        {
            try
            {
                await projectBLL.DeleteProjectAsync(projectId);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
