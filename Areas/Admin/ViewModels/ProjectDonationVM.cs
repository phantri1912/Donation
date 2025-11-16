using Donation.ViewModels;

namespace Donation.Areas.Admin.ViewModels
{
    public class ProjectDonationVM
    {
        public IEnumerable<DonateHistoryVM> Donations { get; set; } = new List<DonateHistoryVM>();
        public decimal TotalAmount { get; set; }
        public decimal Fund { get; set; }
    }
}
