using System;
using System.Collections.Generic;

namespace Donation.ViewModels
{
    public class DashboardVM
    {
        public decimal TotalDonation { get; set; }
        public int TotalProjects { get; set; }

        // Monthly list used in the two tables (month label, total amount, project count)
        public List<MonthlyDonationVM> MonthlyDonations { get; set; } = new List<MonthlyDonationVM>();

        // Raw donation history rows
        public List<DonationVM> Donations { get; set; } = new List<DonationVM>();
    }

    public class MonthlyDonationVM
    {
        // label like "2025-10"
        public string Month { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int ProjectCount { get; set; }
    }

    public class DonationVM
    {
        public int DonateId { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? ProjectName { get; set; }
        public decimal Amount { get; set; }
        public DateTime DonateDate { get; set; }
    }
}
