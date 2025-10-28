using CharityDonation.Data.Models;
using CharityDonation.Data;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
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
