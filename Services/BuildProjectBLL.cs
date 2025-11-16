using Donation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Drawing.Printing;

namespace Donation.Services
{
    public interface IBuildProjectBLL
    {
        public Task<ProjectPageVM> BuildProject(int pendingPage = 1, int approvedPage = 1);
    }
    public class BuildProjectBLL : IBuildProjectBLL
    {
        private readonly IProjectBLL projectBLL;
        private readonly IProjectTypeBLL projectTypeBLL;
        private readonly IOrganizationBLL organizationBLL;
        private readonly IProjectStatusBLL projectStatusBLL;

        public BuildProjectBLL(IProjectBLL projectBLL, IProjectTypeBLL projectTypeBLL, IOrganizationBLL organizationBLL, IProjectStatusBLL projectStatusBLL)
        {
            this.projectBLL = projectBLL;
            this.projectTypeBLL = projectTypeBLL;
            this.organizationBLL = organizationBLL;
            this.projectStatusBLL = projectStatusBLL;
        }
        public async Task<ProjectPageVM> BuildProject(int pendingPage = 1, int approvedPage = 1)
        {
            int pageSize = 5;

            // Lấy dữ liệu từ DB (I/O-bound) bằng async
            var projectsData = await projectBLL.GetAllProjectsAsync();
            var projectTypes = await projectTypeBLL.GetAllProjectTypesAsync();
            var organizations = await organizationBLL.GetAllOrganizationsAsync();
            var projectStatuses = await projectStatusBLL.GetAllProjectStatusAsync();

            // Chuyển đổi trong memory (CPU-bound)

            var all = projectsData.Select(p => new ProjectListVM
            {
                ProjectId = p.ProjectId,
                ProjectName = p.ProjectName,
                Description = p.Description ?? "",
                ProjectTypeName = projectTypes.FirstOrDefault(pt => pt.ProjectTypeId == p.ProjectTypeId)?.TypeName ?? "",
                Fund = p.Fund,
                Image = p.Image ?? Array.Empty<byte>(),
                StartTime = p.StartTime,
                EndTime = p.EndTime,
                OrganizationName = organizations.FirstOrDefault(o => o.OrganizationId == p.OrganizationId)?.Name ?? "",
                Address = p.Address ?? "",
                ProjectStatusName = projectStatuses.FirstOrDefault(ps => ps.ProjectStatusId == p.ProjectStatusId)?.StatusName ?? ""
            }).ToList();

            var pending = all.Where(x => x.ProjectStatusName == "Đã đăng kí").ToList();
            var approved = all.Where(x => x.ProjectStatusName == "Chấp nhận").ToList();

            return new ProjectPageVM
            {
                PendingProjects = pending.Skip((pendingPage - 1) * pageSize).Take(pageSize).ToList(),
                ApprovedProjects = approved.Skip((approvedPage - 1) * pageSize).Take(pageSize).ToList(),

                PendingPage = pendingPage,
                PendingPages = (int)Math.Ceiling(pending.Count / (double)pageSize),

                ApprovedPage = approvedPage,
                ApprovedPages = (int)Math.Ceiling(approved.Count / (double)pageSize),

                newProject = new ProjectVM
                {
                    ProjectTypeList = projectTypes.Select(pt => new SelectListItem
                    {
                        Value = pt.ProjectTypeId.ToString(),
                        Text = pt.TypeName
                    }).ToList(),

                    OrganizationList = organizations.Select(o => new SelectListItem
                    {
                        Value = o.OrganizationId.ToString(),
                        Text = o.Name
                    }).ToList(),

                    ProjectStatusList = projectStatuses.Select(ps => new SelectListItem
                    {
                        Value = ps.ProjectStatusId.ToString(),
                        Text = ps.StatusName
                    }).ToList()
                }
            };
        }
    }
}
