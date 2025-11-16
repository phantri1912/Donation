namespace Donation.ViewModels
{
    public class ProjectPageVM
    {
        public IEnumerable<ProjectListVM>? PendingProjects { get; set; }
        public IEnumerable<ProjectListVM>? ApprovedProjects { get; set; }

        public int PendingPage { get; set; }
        public int PendingPages { get; set; }

        public int ApprovedPage { get; set; }
        public int ApprovedPages { get; set; }

        public ProjectVM? newProject { get; set; }
    }
}
