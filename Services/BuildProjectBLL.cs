using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Services
{
    public interface IBuildProjectVM
    {
        ProjectPageVM BuildProjectPageVM();
    }
    public class BuildProjectBLL
    {
        private readonly ProjectBLL projectBLL;
        private readonly ProjectTypeBLL projectTypeBLL;
        private readonly OrganizationBLL organizationBLL;
        private readonly ProjectStatusBLL projectStatusBLL;

        public BuildProjectBLL(ProjectBLL projectBLL, ProjectTypeBLL projectTypeBLL, OrganizationBLL organizationBLL, ProjectStatusBLL projectStatusBLL)
        {
            this.projectBLL = projectBLL;
            this.projectTypeBLL = projectTypeBLL;
            this.organizationBLL = organizationBLL;
            this.projectStatusBLL = projectStatusBLL;
        }
        public async Task<ProjectPageVM> BuildProjectPageVM()
        {
            // Lấy dữ liệu từ DB (I/O-bound) bằng async
            var projectsData = await projectBLL.GetAllProjectsAsync();
            var projectTypes = await projectTypeBLL.GetAllProjectTypesAsync();
            var organizations = await organizationBLL.GetAllOrganizationsAsync();
            var projectStatuses = await projectStatusBLL.GetAllProjectStatusAsync();

            // Chuyển đổi trong memory (CPU-bound)
            var projects = projectsData.Select(p => new ProjectVM
            {
                ProjectId = p.ProjectId,
                ProjectName = p.ProjectName,
                Description = p.Description ?? "",
                ProjectTypeId = p.ProjectTypeId,
                Fund = p.Fund,
                Image = p.Image ?? Array.Empty<byte>(),
                StartTime = p.StartTime,
                EndTime = p.EndTime,
                OrganizationId = p.OrganizationId,
                Address = p.Address ?? "",
                ProjectStatusId = p.ProjectStatusId,
            }).ToList();

            return new ProjectPageVM
            {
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
                },
                ProjectList = projects
            };
        }
    }
}
