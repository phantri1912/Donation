// Models/PaymentOrder.cs
using System;

namespace CharityDonation.Data.Models
{
    public class PaymentOrder
    {
        public int Id { get; set; } // localOrderId
        public string? PayPalOrderId { get; set; } // PayPal order id (token)
        public int? UserId { get; set; } // nullable for guest donations
        public int? ProjectId { get; set; } // nullable for deposit
        public decimal AmountVND { get; set; } // original VNĐ amount
        public decimal AmountUSD { get; set; } // converted USD (2 decimals)
        public string Purpose { get; set; } = "Donate"; // "Donate" or "Deposit"
        public string Status { get; set; } = "Pending"; // Pending, Completed, Cancelled, Failed
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAtUtc { get; set; }
        public string? PayPalCaptureId { get; set; } // PayPal capture transaction id
    }
}
