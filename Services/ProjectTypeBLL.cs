using CharityDonation.Data;
using CharityDonation.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public interface IProjectTypeBLL
    {
        public Task<List<ProjectType>> GetAllProjectTypesAsync();
        public Task<ProjectType?> GetProjectTypeByNameAsync(string name);
    }
    public class ProjectTypeBLL : IProjectTypeBLL
    {
        private readonly GrabTuThienContext db;
        public ProjectTypeBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public async Task<List<ProjectType>> GetAllProjectTypesAsync()
        {
            return await db.ProjectTypes.ToListAsync();
        }
        public async Task<ProjectType?> GetProjectTypeByNameAsync(string name)
        {
            return await db.ProjectTypes.FirstOrDefaultAsync(pt => pt.TypeName == name);
        }
    }
}
