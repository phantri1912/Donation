namespace Donation.Areas.Project.ViewModels
{
    public class ProjectVM
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public decimal? Fund { get; set; }
        public decimal TotalDonated { get; set; }
        public byte[]? Image { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTime? EndTime { get; set; }
        public int Rating { get; set; } = 0;
        public string ProjectStatus { get; set; } = "không có thông tin";
    }
}
