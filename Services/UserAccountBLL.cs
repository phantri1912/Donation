using CharityDonation.Data;
using CharityDonation.Data.Models;
using CharityDonation.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Services
{
    public class UserAccountBLL
    {
        private readonly GrabTuThienContext _context;
        public UserAccountBLL(GrabTuThienContext context)
        {
            _context = context;
        }
        public async Task<List<UserAccountVM>> GetAllAccountAsync()
        {
            var accounts = await _context.UserAccounts.ToListAsync();
            var accountModels = accounts.Select(a => new UserAccountVM
            {
                UserId = a.UserId,
                FullName = a.FullName,
                Address = a.Address ?? "",
                Phone = a.Phone ?? "",
                Email = a.Email ?? "",
                CreatedAt = a.CreatedAt
            }).ToList();
            return accountModels;
        }
        public async Task<UserAccountVM?> GetAccountByIdAsync(int userId)
        {
            var accounts = await _context.UserAccounts.FindAsync(userId);
            if (accounts == null) return null;
            var accountModel = new UserAccountVM
            {
                UserId = accounts.UserId,
                FullName = accounts.FullName,
                Address = accounts.Address ?? "",
                Phone = accounts.Phone ?? "",
                Email = accounts.Email ?? "",
                CreatedAt = accounts.CreatedAt
            };
            return accountModel;
        }
    }
}
