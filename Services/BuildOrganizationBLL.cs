using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Services
{
    public interface IBuildOrganizationBLL
    {
        public Task<OrgPageVM> BuildOrganization();
    }
    public class BuildOrganizationBLL : IBuildOrganizationBLL
    {
        private readonly IOrganizationBLL _organizationBLL;
        public BuildOrganizationBLL(IOrganizationBLL organizationBLL)
        {
            _organizationBLL = organizationBLL;
        }
        public async Task<OrgPageVM> BuildOrganization()
        {
            // Lấy dữ liệu từ DB (I/O-bound) bằng async
            var organizationsData = await _organizationBLL.GetAllOrganizationsAsync();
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
                newOrg = new OrganizationVM(),
                OrgList = organizations
            };
        }
    }
}
