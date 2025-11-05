using Microsoft.EntityFrameworkCore;
using Donation.Data;
using Donation.Data.Models;

namespace Donation.Services
{
    public interface IProjectStatusBLL
    {
        public Task<List<ProjectStatus>> GetAllProjectStatusAsync();
    }
    public class ProjectStatusBLL : IProjectStatusBLL
    {
        private readonly GrabTuThienContext db;
        public ProjectStatusBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public async Task<List<ProjectStatus>> GetAllProjectStatusAsync()
        {
            return await db.ProjectStatuses.ToListAsync();
        }
    }
}
