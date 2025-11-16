namespace Donation.ViewModels
{
    public class ProjectPageVM
    {
        public ProjectVM? newProject { get; set; }
        public IEnumerable<ProjectListVM>? ProjectList { get; set; }
    }
}
