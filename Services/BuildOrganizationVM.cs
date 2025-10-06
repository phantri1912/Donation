using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Services
{
    public interface IBuildOrganizationVM
    {
        BuildOrganizationVM BuildOrganizationPageVM();
    }
    public class BuildOrganizationVM
    {
        private readonly OrganizationBLL organizationBLL;
        public BuildOrganizationVM(OrganizationBLL organizationBLL)
        {
            this.organizationBLL = organizationBLL;
        }
        public async Task<OrgPageVM> BuildOrganizationPageVM()
        {
            // Lấy dữ liệu từ DB (I/O-bound) bằng async
            var organizationsData = await organizationBLL.GetAllOrganizationsAsync();
            // Chuyển đổi trong memory (CPU-bound)
            var organizations = organizationsData.Select(o => new OrganizationVM
            {
                OrganizationId = o.OrganizationId,
                Name = o.Name,
                Address = o.Address ?? "",
                Phone = o.Phone ?? "",
                Email = o.Email ?? "",
                Logo = o.Logo ?? Array.Empty<byte>(),
            }).ToList();

            return new OrgPageVM
            {
                OrgList = organizations
            };
        }
    }
}
