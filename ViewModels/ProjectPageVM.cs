namespace Donation.ViewModels
{
    public class ProjectPageVM
    {
        public ProjectVM? newProject { get; set; }
        public IEnumerable<ProjectVM>? ProjectList { get; set; }
    }
}
