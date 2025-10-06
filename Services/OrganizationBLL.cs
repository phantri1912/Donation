using CharityDonation.Data;
using CharityDonation.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public class OrganizationBLL
    {
        private readonly GrabTuThienContext db;
        public OrganizationBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public async Task<List<Organization>> GetAllOrganizationsAsync()
        {
            return await db.Organizations.ToListAsync();
        }
        public async Task<Organization?> GetOrganizationByIdAsync(int organizationId)
        {
            return await db.Organizations.FindAsync(organizationId);
        }
        public async Task<Organization?> getOrgByNameAsync(string name)
        {
            return await db.Organizations.FirstOrDefaultAsync(o => o.Name == name);
        }
        public async Task AddOrganizationAsync(Organization organization)
        {
            db.Organizations.Add(organization);
            await db.SaveChangesAsync();
        }
        public async Task UpdateOrganizationAsync(Organization organization)
        {
            db.Organizations.Update(organization);
            await db.SaveChangesAsync();
        }
        public async Task DeleteOrganizationAsync(int organizationId)
        {
            var organization = await db.Organizations.FindAsync(organizationId);
            if (organization != null)
            {
                db.Organizations.Remove(organization);
                await db.SaveChangesAsync();
            }
        }
    }
}
