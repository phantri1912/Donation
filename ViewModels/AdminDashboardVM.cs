namespace Donation.ViewModels
{
    public class AdminDashboardVM
    {
        public IEnumerable<DonateHistoryVM> Donations { get; set; } = new List<DonateHistoryVM>();
        public int TotalProjects { get; set; }
        public decimal TotalAmount { get; set; }

        // Chart: labels = ["2025-01","2025-02",...]
        public List<string> ChartLabels { get; set; } = new List<string>();

        // Dataset 1: tổng tiền theo tháng (mỗi phần tử tương ứng ChartLabels)
        public List<decimal> ChartDataAmounts { get; set; } = new List<decimal>();

        // Dataset 2: số dự án nhận donate theo tháng (mỗi phần tử tương ứng ChartLabels)
        public List<int> ChartDataProjectCounts { get; set; } = new List<int>();
    }
}
