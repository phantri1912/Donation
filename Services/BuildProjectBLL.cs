using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Services
{
    public interface IBuildProjectBLL
    {
        public Task<ProjectPageVM> BuildProject();
        public Task<ProjectPageVM> BuildProject(int id);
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
        public async Task<ProjectPageVM> BuildProject()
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

        public async Task<ProjectPageVM> BuildProject(int id)
        {
            var projectPageVM = await BuildProject();

            var projectList = (projectPageVM.ProjectList ?? Enumerable.Empty<ProjectVM>()).FirstOrDefault(p => p.ProjectId == id);

            projectPageVM.newProject = projectList;
            return projectPageVM;
        }
    }
}
