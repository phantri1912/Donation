using CharityDonation.Data;
using CharityDonation.Data.Models;

namespace CharityDonation.Services
{
    public class OrganizationBLL
    {
        public readonly GrabTuThienContext db;
        public OrganizationBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public List<Organization> GetAllOrganizations()
        {
            return db.Organizations.ToList();
        }
    }
}
