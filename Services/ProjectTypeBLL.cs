using CharityDonation.Data;
using CharityDonation.Data.Models;

namespace CharityDonation.Services
{
    public class ProjectTypeBLL
    {
        public readonly GrabTuThienContext db;
        public ProjectTypeBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public List<ProjectType> GetAllProjectTypes()
        {
            return db.ProjectTypes.ToList();
        }
        public ProjectType? GetProjectTypeByName(string Name)
        {
            return db.ProjectTypes.FirstOrDefault(pt => pt.TypeName == Name);
        }
    }
}
