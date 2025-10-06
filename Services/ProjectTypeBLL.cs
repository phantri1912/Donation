using CharityDonation.Data;
using CharityDonation.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public class ProjectTypeBLL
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
