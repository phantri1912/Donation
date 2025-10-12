using CharityDonation.Data.Models;
using CharityDonation.Data;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public class OrgBankAccountBLL
    {
        private readonly GrabTuThienContext db;
        public OrgBankAccountBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public async Task<List<OrganizationBankAccount>> GetAllOrgBankAccountsAsync()
        {
            return await db.OrganizationBankAccounts.ToListAsync();
        }

        public async Task AddOrgBankAccountAsync(OrganizationBankAccount orgBankAccount)
        {
            db.OrganizationBankAccounts.Add(orgBankAccount);
            await db.SaveChangesAsync();
        }

        public async Task UpdateOrgBankAccountAsync(OrganizationBankAccount orgBankAccount)
        {
            db.OrganizationBankAccounts.Update(orgBankAccount);
            await db.SaveChangesAsync();
        }

        public async Task DeleteOrgBankAccountAsync(int accountId)
        {
            var account = await db.OrganizationBankAccounts.FindAsync(accountId);
            if (account != null)
            {
                db.OrganizationBankAccounts.Remove(account);
                await db.SaveChangesAsync();
            }
        }
    }
}
