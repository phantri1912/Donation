using CharityDonation.Data;
using CharityDonation.Data.Models;
using CharityDonation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public interface IOrganizationBLL
    {
        public Task<List<Organization>> GetAllOrganizationsAsync();
        public Task<Organization?> GetOrganizationByIdAsync(int organizationId);
        public Task<Organization?> getOrgByNameAsync(string name);
        public Task AddOrganizationAsync(Organization org);
        public Task UpdateOrganizationAsync(Organization org);
        public Task DeleteOrganizationAsync(int organizationId);
    }
    public class OrganizationBLL : IOrganizationBLL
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
        public async Task AddOrganizationAsync(Organization org)
        {
            db.Organizations.Add(org);
            await db.SaveChangesAsync();
        }
        public async Task UpdateOrganizationAsync(Organization org)
        {
            db.Organizations.Update(org);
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
