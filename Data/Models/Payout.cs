using System;

namespace Donation.Data.Models
{
    public class Payout
    {
        public int PayoutId { get; set; }
        public int UserId { get; set; }
        public int ProjectId { get; set; }
        public decimal Amount { get; set; }
        public string ReceiverEmail { get; set; }
        public string PayPalPayoutId { get; set; }
        public DateTime CreatedAtUtc { get; set; }

        public virtual UserAccount User { get; set; }
        public virtual Project Project { get; set; }
    }
}
