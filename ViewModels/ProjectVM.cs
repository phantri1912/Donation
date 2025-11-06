using Microsoft.AspNetCore.Mvc.Rendering;

namespace Donation.ViewModels
{
    public class ProjectVM
    {
        public int ProjectId { get; set; }
        public string? Description { get; set; }
        public int ProjectTypeId { get; set; }
        public List<SelectListItem>? ProjectTypeList { get; set; }
        public string? ProjectName { get; set; }
        public decimal? Fund { get; set; }
        public byte[]? Image { get; set; }
        public IFormFile? ImageFile { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int? OrganizationId { get; set; }
        public List<SelectListItem>? OrganizationList { get; set; }
        public string? Address { get; set; }
        public int ProjectStatusId { get; set; }
        public List<SelectListItem>? ProjectStatusList { get; set; }
    }
}
