using Donation.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Donation.ViewModels;
using Donation.Data.Models;
using Donation.Services;
using Microsoft.AspNetCore.Authorization;

namespace Donation.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrgController : Controller
    {
        private readonly IOrganizationBLL _organizationBLL;
        private readonly IBuildOrganizationBLL _buildOrganizationBLL;
        public OrgController(IOrganizationBLL organizationBLL, IBuildOrganizationBLL buildOrganizationBLL)
        {
            _organizationBLL = organizationBLL;
            _buildOrganizationBLL = buildOrganizationBLL;
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _buildOrganizationBLL.BuildOrganization();
            return View(model);
        }

        [HttpPost]
        [ActionName("AddOrg")]
        public async Task<IActionResult> AddOrgAsync(OrgPageVM viewModel, IFormFile? LogoFile)
        {
            try
            {
                if (viewModel.newOrg == null ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Name) ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Address) ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Phone) ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Email))
                {
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin";
                    return View("AddOrg");
                }

                var orgs = await _organizationBLL.getOrgByNameAsync(viewModel.newOrg.Name);
                if (orgs != null)
                {
                    ViewBag.Error = "Tổ chức đã tồn tại";
                    return View("AddOrg");
                }
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await LogoFile.CopyToAsync(memoryStream);
                        viewModel.newOrg.Logo = memoryStream.ToArray();
                    }
                }
                else
                {
                    viewModel.newOrg.Logo = null; 
                }
                Organization organization = new Organization
                {
                    Name = viewModel.newOrg.Name!,
                    Address = viewModel.newOrg.Address,
                    Phone = viewModel.newOrg.Phone,
                    Email = viewModel.newOrg.Email,
                    Logo = viewModel.newOrg.Logo,
                    CreatedAt = viewModel.newOrg.CreateAt,
                };

                await _organizationBLL.AddOrganizationAsync(organization);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
        [HttpPost]
        [ActionName("EditOrg")]
        public async Task<IActionResult> EditOrgAsync(OrgPageVM viewModel, IFormFile? LogoFile)
        {
            try
            {
                if (viewModel.newOrg == null ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Name) ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Address) ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Phone) ||
                    string.IsNullOrWhiteSpace(viewModel.newOrg.Email))
                {
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin";
                    return View("Index");
                }
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await LogoFile.CopyToAsync(memoryStream);
                        viewModel.newOrg.Logo = memoryStream.ToArray();
                    }
                }
                Organization organization = new Organization
                {
                    OrganizationId = viewModel.newOrg.OrganizationId,
                    Name = viewModel.newOrg.Name!,
                    Address = viewModel.newOrg.Address,
                    Phone = viewModel.newOrg.Phone,
                    Email = viewModel.newOrg.Email,
                    Logo = viewModel.newOrg.Logo,
                    CreatedAt = viewModel.newOrg.CreateAt
                };
                await _organizationBLL.UpdateOrganizationAsync(organization);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
        [HttpPost]
        [ActionName("DeleteOrg")]
        public async Task<IActionResult> DeleteOrgAsync(int organizationId)
        {
            try
            {
                await _organizationBLL.DeleteOrganizationAsync(organizationId);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
