using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Services
{
    public interface IBuildProjectVM
    {
        ProjectPageVM BuildProjectPageVM();
    }
    public class BuildProjectVM
    {
        private readonly ProjectBLL projectBLL;
        private readonly ProjectTypeBLL projectTypeBLL;
        private readonly OrganizationBLL organizationBLL;
        private readonly ProjectStatusBLL projectStatusBLL;

        public BuildProjectVM(ProjectBLL projectBLL, ProjectTypeBLL projectTypeBLL, OrganizationBLL organizationBLL, ProjectStatusBLL projectStatusBLL)
        {
            this.projectBLL = projectBLL;
            this.projectTypeBLL = projectTypeBLL;
            this.organizationBLL = organizationBLL;
            this.projectStatusBLL = projectStatusBLL;
        }
        public ProjectPageVM BuildProjectPageVM()
        {
            var projects = projectBLL.GetAllProjects().Select(p => new ProjectVM
            {
                ProjectId = p.ProjectId,
                ProjectName = p.ProjectName,
                Description = p.Description,
                ProjectTypeId = p.ProjectTypeId,
                Fund = p.Fund,
                Image = p.Image,
                StartTime = p.StartTime,
                EndTime = p.EndTime,
                OrganizationId = p.OrganizationId,
                Address = p.Address,
                ProjectStatusId = p.ProjectStatusId,
            }).ToList();

            return new ProjectPageVM
            {
                newProject = new ProjectVM
                {
                    ProjectTypeList = projectTypeBLL.GetAllProjectTypes()
                        .Select(pt => new SelectListItem
                        {
                            Value = pt.ProjectTypeId.ToString(),
                            Text = pt.TypeName
                        }).ToList(),

                    OrganizationList = organizationBLL.GetAllOrganizations()
                        .Select(o => new SelectListItem
                        {
                            Value = o.OrganizationId.ToString(),
                            Text = o.Name
                        }).ToList(),

                    ProjectStatusList = projectStatusBLL.GetAllProjectStatus()
                        .Select(ps => new SelectListItem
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
