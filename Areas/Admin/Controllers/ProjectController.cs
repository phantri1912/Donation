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
        public readonly IProjectBLL _projectBLL;
        public readonly IBuildProjectBLL _buildProject;
        public ProjectController(GrabTuThienContext _context, IBuildProjectBLL buildProjectBLL, IProjectBLL projectBLL)
        {
            _projectBLL = projectBLL;
            _buildProject = buildProjectBLL;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _buildProject.BuildProject();
            return View(model);
        }

        [HttpPost]
        [ActionName("AddProject")]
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
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }

                var projects = await _projectBLL.getProjectByNameAsync(viewModel.newProject.ProjectName);
                if (projects != null)
                {
                    ViewBag.Error = "Dự án đã tồn tại";
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }

                Project project = new Project()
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

                await _projectBLL.AddProjectAsync(project);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditProject(ProjectPageVM viewModel)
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
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }
                var projects = await _projectBLL.getProjectByNameAsync(viewModel.newProject.ProjectName);
                if (projects != null && projects.ProjectId != viewModel.newProject.ProjectId)
                {
                    ViewBag.Error = "Dự án đã tồn tại";
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }
                var project = new Project()
                {
                    ProjectId = viewModel.newProject.ProjectId,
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
                await _projectBLL.UpdateProjectAsync(project);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProject(int projectId)
        {
            try
            {
                await _projectBLL.DeleteProjectAsync(projectId);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
