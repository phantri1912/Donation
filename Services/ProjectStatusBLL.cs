using CharityDonation.Data.Models;
using CharityDonation.Data;

namespace CharityDonation.Services
{
    public class ProjectStatusBLL
    {
        public readonly GrabTuThienContext db;
        public ProjectStatusBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public List<ProjectStatus> GetAllProjectStatus()
        {
            return db.ProjectStatuses.ToList();
        }
    }
}
