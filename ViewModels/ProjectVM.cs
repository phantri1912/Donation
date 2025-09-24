namespace Donation.ViewModels
{
    public class ProjectVM
    {
        public int ProjectId { get; set; }

        public string Description { get; set; }

        public string ProjectType { get; set; }

        public string ProjectName { get; set; }

        public decimal Fund { get; set; }

        public byte[] Image { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public string OrganizationName { get; set; }

        public string Address { get; set; }
    }
}
