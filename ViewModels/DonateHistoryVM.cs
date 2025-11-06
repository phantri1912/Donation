using Donation.Data.Models;
using System;

namespace Donation.ViewModels
{
    public class DonateHistoryVM
    {
        // Khóa (trong Donation / DonationMoney bạn gọi là DonationId hoặc DonationId)
        public int DonateId { get; set; }

        // Nếu có transaction id (PayPal...)
        public string? PayPalTransactionId { get; set; }

        // Thông tin project
        public int? ProjectId { get; set; }
        public string? ProjectName { get; set; }
        public Project? Project { get; set; }

        // Thông tin người donate (có thể là user đã đăng ký hoặc guest)
        public int? UserId { get; set; }
        public UserAccount? User { get; set; }
        public int? GuestId { get; set; }
        public Guest? Guest { get; set; }

        // Trường tiện lợi để hiển thị
        public string? UserFullName { get; set; }
        public string? UserEmail { get; set; }

        // Số tiền và thời gian (nullable để tránh lỗi nếu CreatedAt null)
        public decimal Amount { get; set; }
        public DateTime? DonateDate { get; set; }
    }
}
