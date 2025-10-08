using CharityDonation.Data;
using CharityDonation.ViewModels;

namespace CharityDonation.Services
{
    public class DonateHistoryBLL
    {
        private readonly GrabTuThienContext _context;
        public UserAccountBLL userAccountBLL;
        public GuestBLL guestBLL;
        public DonateHistoryBLL(GrabTuThienContext context)
        {
            _context = context;
            userAccountBLL = new UserAccountBLL(_context);
            guestBLL = new GuestBLL(_context);
        }
        public async Task<List<DonateHistoryVM>> GetAllDonationsAsync()
        {
            var result = await Task.FromResult(_context.Donations.ToList());
            var histories = result.Select(d => new DonateHistoryVM
            {
                DonateId = d.DonationId,
                UserId = d.UserId,
                User = d.User,
                GuestId = d.GuestId,
                Guest = d.Guest,
                ProjectId = d.ProjectId,
                Project = d.Project,
                Amount = d.Amount,
                DonateDate = d.CreatedAt
            }).ToList();

            return histories;
        }
        public async Task<decimal> GetTotalDonationsAsync()
        {
            return await Task.FromResult(_context.Donations.Sum(d => d.Amount));
        }
    }
}
