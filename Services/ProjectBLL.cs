using Donation.Areas.Admin.ViewModels;
using Donation.Data;
using Donation.Data.Models;
using Donation.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace Donation.Services
{
    public interface IProjectBLL
    {
        public Task<Project?> GetProjectByNameAsync(string projectName);
        public Task<List<Project>> GetProjectByTypeAsync(string type);
        public Task<Project?> GetProjectByIdAsync(int projectId);
        public Task<List<Project>> GetAllProjectsAsync();
        public Task AddProjectAsync(Project project);
        public Task UpdateProjectAsync(Project project);
        public Task DeleteProjectAsync(int projectId);
        public Task ChangeStatusAsync(int projectId, int statusId);
        public Task<ProjectDonationVM> GetDonationHistoryAsync(int projectId);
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

        public async Task<Project?> GetProjectByNameAsync(string projectName)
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
                project.ProjectStatusId = 3;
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

        public async Task<ProjectDonationVM> GetDonationHistoryAsync(int projectId)
        {
            var vm = new ProjectDonationVM();

            var dmList = await db.Set<DonationMoney>()
                    .AsNoTracking()
                    .Include(dm => dm.Project)
                    .Include(dm => dm.User)
                    .Where(dm => dm.ProjectId == projectId)
                    .ToListAsync();

            var mapped = dmList.Select(x => new DonateHistoryVM
            {
                DonateId = x.DonationId,
                PayPalTransactionId = x.PayPalTransactionId,
                ProjectId = x.ProjectId,
                Project = x.Project,
                ProjectName = x.Project?.ProjectName,
                UserId = x.UserId,
                User = x.User,
                GuestId = null,
                Guest = null,
                UserFullName = x.User?.FullName ?? x.User?.Email ?? "Unknown",
                UserEmail = x.User?.Email,
                Amount = x.Amount,
                DonateDate = x.CreatedAt
            })
            .OrderByDescending(x => x.DonateDate)
            .ToList();

            vm.Donations = mapped;
            vm.TotalAmount = mapped.Sum(x => x.Amount);
            vm.Fund = dmList.FirstOrDefault()?.Project?.Fund ?? 0;
            return vm;
        }
    }
}
