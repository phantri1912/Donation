using CharityDonation.Data.Models;

namespace CharityDonation.ViewModels
{
    public class DonateHistoryVM
    {
        public int DonateId { get; set; }
        public int? UserId { get; set; }
        public UserAccount? User { get; set; }
        public int? GuestId { get; set; }
        public Guest? Guest { get; set; }
        public int? ProjectId { get; set; }
        public Project? Project { get; set; }
        public decimal Amount { get; set; }
        public DateTime DonateDate { get; set; }
    }
}
