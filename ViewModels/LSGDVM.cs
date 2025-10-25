using CharityDonation.Data.Models;

namespace CharityDonation.ViewModels
{
    public class LSGDVM
    {
        public string? PayPalTransactionId { get; set; }

        public int DonationId { get; set; }

        public string? ProjectName { get; set; }

        public decimal Amount { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
}
