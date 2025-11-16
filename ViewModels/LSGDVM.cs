using Donation.Data.Models;

namespace Donation.ViewModels
{
    public class LSGDVM
    {
        public int TransactionId { get; set; }  // DonationId hoặc PayoutId
        public string PayPalTransactionId { get; set; }
        public string ProjectName { get; set; } // Có thể null nếu là RÚT TIỀN
        public decimal Amount { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Type { get; set; } // "Nạp tiền" hoặc "Rút tiền"
    }

}
