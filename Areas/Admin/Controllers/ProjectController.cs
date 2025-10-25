using CharityDonation.ViewModels;
using CharityDonation.Data.Models;
using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProjectController : Controller
    {
        public readonly GrabTuThienContext db;
        public readonly ProjectBLL projectBLL;
        public readonly ProjectTypeBLL projectTypeBLL;
        public readonly OrganizationBLL organizationBLL;
        public readonly ProjectStatusBLL projectStatusBLL;
        public readonly BuildProjectBLL buildProjectVM;
        public ProjectController(GrabTuThienContext _context)
        {
            db = _context;
            projectBLL = new ProjectBLL(db);
            projectTypeBLL = new ProjectTypeBLL(db);
            organizationBLL = new OrganizationBLL(db);
            projectStatusBLL = new ProjectStatusBLL(db);
            buildProjectVM = new BuildProjectBLL(projectBLL, projectTypeBLL, organizationBLL, projectStatusBLL);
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
        [HttpPost]
        public async Task<IActionResult> AddProject(ProjectPageVM viewModel)
        {
            try
            {
                // Kiểm tra đầu vào
                if (viewModel.newProject == null ||
                    viewModel.newProject.ProjectTypeId == 0 ||
                    viewModel.newProject.OrganizationId == 0 ||
                    viewModel.newProject.ProjectStatusId == 0 ||
                    string.IsNullOrWhiteSpace(viewModel.newProject.ProjectName))
                {
                    TempData["ErrorMessage"] = "Vui lòng chọn đầy đủ thông tin.";
                    return RedirectToAction("Index");
                }

                // Kiểm tra trùng tên dự án
                var projects = await projectBLL.getProjectByNameAsync(viewModel.newProject.ProjectName);
                if (projects != null)
                {
                    TempData["ErrorMessage"] = "Dự án đã tồn tại.";
                    return RedirectToAction("Index");
                }

                // Lưu dự án mới
                var project = new Data.Models.Project()
                {
                    Description = viewModel.newProject.Description,
                    ProjectTypeId = viewModel.newProject.ProjectTypeId,
                    ProjectName = viewModel.newProject.ProjectName ?? string.Empty,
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

                TempData["SuccessMessage"] = "Thêm dự án thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Index");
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
