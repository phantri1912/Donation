using Donation.Areas.Project.ViewModels;
using Donation.Data;
using Donation.Services;
using Donation.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Donation.Areas.Project.Controllers
{

    [Area("Project")]
    [Route("Project/[controller]/[action]")]
    public class ProjectController : Controller
    {
        private readonly GrabTuThienContext _context;
        private readonly IProjectBLL _projectBLL;
        public ProjectController(GrabTuThienContext context, IProjectBLL projectBLL)
        {
            _context = context;
            _projectBLL = projectBLL;
        }

        public async Task<IActionResult> Index(int choice = 0)
        {
            // Lấy dữ liệu chung trước
            var query = _context.Projects
                .Include(p => p.ProjectStatus)
                .Where(p => p.ProjectStatus.StatusName == "Chấp nhận"
                         || p.ProjectStatus.StatusName == "Đã hoàn thành")
                .Include(p => p.User)
                .Include(p => p.Feedbacks)
                .Select(p => new ViewModels.ProjectVM
                {
                    ProjectId = p.ProjectId,
                    ProjectName = p.ProjectName,
                    Fund = p.Fund,
                    TotalDonated = p.TotalDonated,
                    Image = p.Image,
                    Description = p.Description ?? string.Empty,
                    EndTime = p.EndTime,
                    Rating = p.Feedbacks.Any()
                        ? (int)Math.Round(p.Feedbacks.Average(f => f.Rating))
                        : 0,
                    ProjectStatus = p.ProjectStatus.StatusName
                });
            switch (choice)
            {
                case 1:  // Tên tăng dần
                    query = query.OrderBy(p => p.ProjectName);
                    break;

                case 2:  // Tên giảm dần
                    query = query.OrderByDescending(p => p.ProjectName);
                    break;

                case 3:  // Số tiền kêu gọi (Fund) tăng dần
                    query = query.OrderBy(p => p.Fund);
                    break;

                case 4:  // Fund giảm dần
                    query = query.OrderByDescending(p => p.Fund);
                    break;

                case 5:  // Rating cao → thấp
                    query = query.OrderByDescending(p => p.Rating);
                    break;

                case 6:  // Rating thấp → cao
                    query = query.OrderBy(p => p.Rating);
                    break;

                case 7:  // Ngày kết thúc gần nhất
                    query = query.OrderBy(p => p.EndTime);
                    break;

                case 8:  // Ngày kết thúc xa nhất
                    query = query.OrderByDescending(p => p.EndTime);
                    break;

                default:
                    // mặc định sắp xếp theo ProjectId mới nhất
                    query = query.OrderByDescending(p => p.ProjectId);
                    break;
            }

            var projects = await query.ToListAsync();
            return View("~/Areas/Project/Views/Project/Index.cshtml", projects);
        }


        public async Task<IActionResult> Details(int id)
        {
            // Load project entity first so we can also query related feedbacks
            var projectEntity = await _context.Projects
                .Include(p => p.ProjectStatus)
                .Where(p => p.ProjectStatus.StatusName == "Chấp nhận" || p.ProjectStatus.StatusName == "Đã hoàn thành")
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (projectEntity == null) return NotFound();

            // Map main project fields to VM
            var project = new ProjectDetailVM
            {
                ProjectId = projectEntity.ProjectId,
                ProjectName = projectEntity.ProjectName,
                Fund = projectEntity.Fund,
                TotalDonated = projectEntity.TotalDonated,
                Image = projectEntity.Image,
                Description = projectEntity.Description ?? string.Empty,
                UserName = projectEntity.User?.FullName ?? string.Empty,
                UserId = projectEntity.UserId
            };

            // Load feedbacks for this project (newest first) and map to FeedbackVM
            var feedbacks = await _context.Set<Donation.Data.Models.Feedback>()
                .Include(f => f.User)
                .Where(f => f.ProjectId == id)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new FeedbackVM
                {
                    FeedbackId = f.FeedbackId,
                    UserId = f.UserId,
                    UserName = f.User != null ? (f.User.FullName ?? f.User.Email ?? "") : string.Empty,
                    Rating = f.Rating,
                    Comment = f.Comment,
                    CreatedAt = f.CreatedAt
                })
                .ToListAsync();

            project.Feedbacks = feedbacks;

            return View("~/Areas/Project/Views/Project/Details.cshtml", project);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFeedback(int projectId, int rating, string? comment)
        {
            // Ensure user is logged in
            if (!User.Identity?.IsAuthenticated == true)
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để gửi bình luận.";
                return RedirectToAction(nameof(Details), new { id = projectId });
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                TempData["ErrorMessage"] = "Không xác định được người dùng.";
                return RedirectToAction(nameof(Details), new { id = projectId });
            }

            var userId = int.Parse(userIdClaim.Value);

            // Basic validation
            if (rating < 1 || rating > 5)
            {
                TempData["ErrorMessage"] = "Rating không hợp lệ (1-5).";
                return RedirectToAction(nameof(Details), new { id = projectId });
            }

            var fb = new Donation.Data.Models.Feedback
            {
                ProjectId = projectId,
                UserId = userId,
                Rating = rating,
                Comment = comment ?? string.Empty,
                CreatedAt = DateTime.Now
            };

            try
            {
                _context.Feedbacks.Add(fb);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Gửi bình luận thành công.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi gửi bình luận: " + ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = projectId });
        }

        [HttpGet]
        public async Task<IActionResult> GetProjectHistory(int projectId)
        {
            var donations = await _projectBLL.GetDonationHistoryAsync(projectId);
            return View(donations);
        }

        public async Task<IActionResult> Donate(int id)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null) return NotFound();
            ViewBag.IsLoggedIn = User.Identity?.IsAuthenticated == true; 
            return View(project);
        }
        public async Task<IActionResult> GetMyProject()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            var userId = int.Parse(userIdClaim.Value);

            var projects = await _context.Projects.Where(p => p.UserId == userId)
                .Include(p => p.ProjectStatus)
                .Select(p => new MyProjectVM
                {
                    ProjectId = p.ProjectId,
                    ProjectName = p.ProjectName,
                    Fund = p.Fund,
                    TotalDonated = p.TotalDonated,
                    Image = p.Image,
                    Description = p.Description ?? string.Empty,
                    ProjectStatusName = p.ProjectStatus.StatusName
                }).ToListAsync();
            return View(projects);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var vm = new ProjectToSaveVM
            {
                ProjectTypeList = _context.ProjectTypes
                    .Select(x => new SelectListItem { Value = x.ProjectTypeId.ToString(), Text = x.TypeName }).ToList(),
                OrganizationList = _context.Organizations
                    .Select(x => new SelectListItem { Value = x.OrganizationId.ToString(), Text = x.Name }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProjectToSaveVM input) 
        {
            try
            {
                if (input == null ||
                    input.ProjectTypeId == 0 ||
                    input.OrganizationId == 0 ||
                    string.IsNullOrWhiteSpace(input.ProjectName))
                {
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin dự án.";
                }

                var exists = await _projectBLL.GetProjectByNameAsync(input.ProjectName);
                if (exists != null)
                {
                    ViewBag.Error = "Dự án đã tồn tại.";
                }

                // --- Xử lý ảnh upload ---
                byte[]? imageBytes = null;
                if (input.ImageFile != null && input.ImageFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await input.ImageFile.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

                var project = new Data.Models.Project()
                {
                    Description = input.Description,
                    ProjectTypeId = input.ProjectTypeId,
                    ProjectName = input.ProjectName ?? string.Empty,
                    Fund = input.Fund,
                    Image = imageBytes,
                    StartTime = input.StartTime,
                    EndTime = input.EndTime,
                    OrganizationId = input.OrganizationId,
                    Address = input.Address,
                    ProjectStatusId = 1,
                    CreatedAt = DateTime.Now,
                    UserId = int.Parse(userIdClaim.Value),
                    TotalDonated = 0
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

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var project = await _projectBLL.GetProjectByIdAsync(id);
            if (project == null) return NotFound();

            var model = new ProjectToSaveVM
            {
                ProjectId = id,
                ProjectName = project.ProjectName,
                Description = project.Description,
                Fund = project.Fund,
                Image = project.Image,
                StartTime = project.StartTime,
                EndTime = project.EndTime,
                OrganizationId = project.OrganizationId,
                Address = project.Address,
                ProjectTypeList = await _context.ProjectTypes
                    .Select(x => new SelectListItem
                    {
                        Value = x.ProjectTypeId.ToString(),
                        Text = x.TypeName,
                        Selected = (x.ProjectTypeId == project.ProjectTypeId)
                    }).ToListAsync(),
                OrganizationList = await _context.Organizations
                    .Select(x => new SelectListItem
                    {
                        Value = x.OrganizationId.ToString(),
                        Text = x.Name,
                        Selected = (x.OrganizationId == project.OrganizationId)
                    }).ToListAsync()
            };

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> Update(ProjectToSaveVM input)
        {
            try 
            {
                if (input == null ||
                    input.ProjectTypeId == 0 ||
                    input.OrganizationId == 0 ||
                    string.IsNullOrWhiteSpace(input.ProjectName))
                {
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin dự án.";
                }

                var duplicate = await _projectBLL.GetProjectByNameAsync(input.ProjectName);
                if (duplicate != null && duplicate.ProjectId != input.ProjectId)
                {
                    ViewBag.Error = "Tên dự án đã tồn tại.";
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

                var existroject = await _context.Projects.FirstOrDefaultAsync(p => p.ProjectId == input.ProjectId);
                if (existroject == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy dự án để cập nhật.";
                    return RedirectToAction("GetMyProject");
                }

                // --- Xử lý ảnh upload ---
                if (input.ImageFile != null && input.ImageFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await input.ImageFile.CopyToAsync(ms);
                    existroject.Image = ms.ToArray();
                }

                existroject.Description = input.Description;
                existroject.ProjectTypeId = input.ProjectTypeId;
                existroject.ProjectName = input.ProjectName ?? string.Empty;
                existroject.Fund = input.Fund;
                existroject.StartTime = input.StartTime;
                existroject.EndTime = input.EndTime;
                existroject.OrganizationId = input.OrganizationId;
                existroject.Address = input.Address;

                await _projectBLL.UpdateProjectAsync(existroject);
                TempData["SuccessMessage"] = "Cập nhật dự án thành công!";
                return RedirectToAction("GetMyProject");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi cập nhật dự án: " + ex.Message;
                return RedirectToAction("GetMyProject");
            }
        }
    }
}
