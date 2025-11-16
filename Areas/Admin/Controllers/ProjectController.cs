using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Donation.ViewModels;
using Donation.Services;
using Donation.Data.Models;

namespace Donation.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProjectController : Controller
    {
        private readonly IProjectBLL _projectBLL;
        private readonly IBuildProjectBLL _buildProject;

        public ProjectController(IBuildProjectBLL buildProjectBLL, IProjectBLL projectBLL)
        {
            _projectBLL = projectBLL;
            _buildProject = buildProjectBLL;
        }

        // ======== GET: Admin/Project =========
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _buildProject.BuildProject();
            return View(model);
        }

        // ======== POST: Add Project =========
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
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin dự án.";
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }

                var exists = await _projectBLL.GetProjectByNameAsync(viewModel.newProject.ProjectName);
                if (exists != null)
                {
                    ViewBag.Error = "Dự án đã tồn tại.";
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }

                // --- Xử lý ảnh upload ---
                byte[]? imageBytes = null;
                if (viewModel.newProject.ImageFile != null && viewModel.newProject.ImageFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await viewModel.newProject.ImageFile.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }

                var project = new Data.Models.Project()
                {
                    Description = viewModel.newProject.Description,
                    ProjectTypeId = viewModel.newProject.ProjectTypeId,
                    ProjectName = viewModel.newProject.ProjectName ?? string.Empty,
                    Fund = viewModel.newProject.Fund,
                    Image = imageBytes,
                    StartTime = viewModel.newProject.StartTime,
                    EndTime = viewModel.newProject.EndTime,
                    OrganizationId = viewModel.newProject.OrganizationId,
                    Address = viewModel.newProject.Address,
                    ProjectStatusId = viewModel.newProject.ProjectStatusId,
                    CreatedAt = DateTime.Now,
                };

                await _projectBLL.AddProjectAsync(project);
                TempData["SuccessMessage"] = "Thêm dự án thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi thêm dự án: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // ======== POST: Edit Project =========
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
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin.";
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }

                var existing = await _projectBLL.GetProjectByIdAsync(viewModel.newProject.ProjectId);
                if (existing == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy dự án để sửa.";
                    return RedirectToAction("Index");
                }

                // Kiểm tra trùng tên
                var duplicate = await _projectBLL.GetProjectByNameAsync(viewModel.newProject.ProjectName);
                if (duplicate != null && duplicate.ProjectId != viewModel.newProject.ProjectId)
                {
                    ViewBag.Error = "Tên dự án đã tồn tại.";
                    var model = await _buildProject.BuildProject();
                    model.newProject = viewModel.newProject;
                    return View("Index", model);
                }

                // Cập nhật các trường
                existing.ProjectName = viewModel.newProject.ProjectName ?? string.Empty;
                existing.Description = viewModel.newProject.Description;
                existing.ProjectTypeId = viewModel.newProject.ProjectTypeId;
                existing.OrganizationId = viewModel.newProject.OrganizationId;
                existing.ProjectStatusId = viewModel.newProject.ProjectStatusId;
                existing.Fund = viewModel.newProject.Fund;
                existing.StartTime = viewModel.newProject.StartTime;
                existing.EndTime = viewModel.newProject.EndTime;
                existing.Address = viewModel.newProject.Address;

                // Nếu có upload ảnh mới
                if (viewModel.newProject.ImageFile != null && viewModel.newProject.ImageFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await viewModel.newProject.ImageFile.CopyToAsync(ms);
                    existing.Image = ms.ToArray();
                }

                await _projectBLL.UpdateProjectAsync(existing);
                TempData["SuccessMessage"] = "Cập nhật dự án thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi chỉnh sửa: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // ======== POST: Delete Project =========
        [HttpPost]
        public async Task<IActionResult> DeleteProject(int projectId)
        {
            try
            {
                await _projectBLL.DeleteProjectAsync(projectId);
                TempData["SuccessMessage"] = "Xóa dự án thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi xóa: " + ex.Message;
                return RedirectToAction("Index");
            }
        }
        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int projectId)
        {
            var project = await _projectBLL.GetProjectByIdAsync(projectId);
            if (project == null)
            {
                TempData["Error"] = "Không tìm thấy dự án.";
                return RedirectToAction("Index");
            }

            project.ProjectStatusId = 2; // 2 = đã duyệt
            await _projectBLL.UpdateProjectAsync(project);

            TempData["Success"] = "Cập nhật trạng thái thành công!";
            return RedirectToAction("Index");
        }
        // ======== GET: Load ảnh từ DB =========
        [HttpGet]
        public async Task<IActionResult> GetImage(int id)
        {
            var project = await _projectBLL.GetProjectByIdAsync(id);
            if (project?.Image == null)
                return File("~/images/no-image.jpg", "image/jpeg");

            return File(project.Image, "image/jpeg");
        }

/*        [HttpPost]
        public async Task<IActionResult> GetProjectDonate (int id)
        {
            
        }*/
    }
}
