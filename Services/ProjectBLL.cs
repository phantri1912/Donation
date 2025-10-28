using CharityDonation.Data;
using CharityDonation.Data.Models;
using CharityDonation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public interface IProjectBLL 
    {
        public Task<Project?> getProjectByNameAsync(string projectName);
        public Task<List<Project>> GetProjectByTypeAsync(string type);
        public Task<Project?> GetProjectByIdAsync(int projectId);
        public Task<List<Project>> GetAllProjectsAsync();
        public Task AddProjectAsync(Project project);
        public Task UpdateProjectAsync(Project project);
        public Task DeleteProjectAsync(int projectId);
        public Task ChangeStatusAsync(int projectId, int statusId);
    }
    public class ProjectBLL : IProjectBLL
    {
        public readonly GrabTuThienContext db;
        public readonly ProjectTypeBLL? projectTypeBLL;
        public ProjectBLL(GrabTuThienContext _context, ProjectTypeBLL? _projectTypeBLL = null)
        {
            db = _context;
            projectTypeBLL = _projectTypeBLL;
        }

        public async Task<Project?> getProjectByNameAsync(string projectName)
        {
            return await db.Projects.FirstOrDefaultAsync(p => p.ProjectName == projectName);
        }

        public async Task<List<Project>> GetProjectByTypeAsync(string type)
        {
            var typeId = await db.ProjectTypes
                                 .Where(t => t.TypeName == type)
                                 .Select(t => t.ProjectTypeId)
                                 .FirstOrDefaultAsync();

            return await db.Projects
                           .Where(p => p.ProjectTypeId == typeId)
                           .ToListAsync();
        }
        public async Task<Project?> GetProjectByIdAsync(int projectId)
        {
            return await db.Projects.FindAsync(projectId);
        }

        public async Task<List<Project>> GetAllProjectsAsync()
        {
            return await db.Projects.ToListAsync();
        }
        public async Task AddProjectAsync(Project project)
        {
            db.Projects.Add(project); // thao tác memory
            await db.SaveChangesAsync(); // async I/O
        }
        public async Task UpdateProjectAsync(Project project)
        {
            db.Projects.Update(project);
            await db.SaveChangesAsync();
        }
        public async Task DeleteProjectAsync(int projectId)
        {
            var project = await db.Projects.FindAsync(projectId);
            if (project != null)
            {
                db.Projects.Remove(project);
                await db.SaveChangesAsync();
            }
        }

        public async Task ChangeStatusAsync(int projectId, int statusId)
        {
            var project = await db.Projects.FindAsync(projectId);
            if (project != null)
            {
                project.ProjectStatusId = statusId;
                await db.SaveChangesAsync();
            }
        }
    }
}
