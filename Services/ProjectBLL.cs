using CharityDonation.Data;
using CharityDonation.Data.Models;
using CharityDonation.ViewModels;

namespace CharityDonation.Services
{
    public class ProjectBLL
    {
        public readonly Data.GrabTuThienContext db;
        public readonly ProjectTypeBLL projectTypeBLL;
        public ProjectBLL(GrabTuThienContext context)
        {
            db = context;
        }
        public Project? getProjectByName (string projectName)
        {
            return db.Projects.FirstOrDefault(p => p.ProjectName == projectName);
        }

        public List<Project> GetProjectByType (string Type)
        {
            var typeId = projectTypeBLL.GetProjectTypeByName(Type)?.ProjectTypeId;
            return db.Projects.Where(p => p.ProjectTypeId == typeId).ToList();
        }
        public List<Project> GetAllProjects()
        {
            return db.Projects.ToList();
        }
        public void AddProject(Project project)
        {
            db.Projects.Add(project);
            db.SaveChanges();
        }
        public void UpdateProject(Project project)
        {
            db.Projects.Update(project);
            db.SaveChanges();
        }
        public void DeleteProject(int projectId)
        {
            var project = db.Projects.Find(projectId);
            if (project != null)
            {
                db.Projects.Remove(project);
                db.SaveChanges();
            }
        }

        public void ChangeStatus(int projectId, int statusId)
        {
            var project = db.Projects.Find(projectId);
            if (project != null)
            {
                project.ProjectStatusId = statusId;
                db.SaveChanges();
            }
        }
    }
}
