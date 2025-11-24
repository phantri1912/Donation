namespace Donation.Areas.Project.ViewModels
{
    public class ProjectDetailVM
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public byte[]? Image { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal? Fund { get; set; }
        public decimal TotalDonated { get; set; }
        public int? UserId { get; set; }
        // List of feedbacks (ratings + comments) for this project
        public List<FeedbackVM> Feedbacks { get; set; } = new List<FeedbackVM>();
    }
}
