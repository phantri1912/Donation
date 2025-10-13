using CharityDonation.ViewModels;
using CharityDonation.Data.Models;
using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrgController : Controller
    {
        private readonly GrabTuThienContext db;
        private readonly OrganizationBLL organizationBLL;
        private readonly BuildOrganizationBLL buildOrganizationVM;
        public OrgController(GrabTuThienContext _context)
        {
            db = _context;
            organizationBLL = new OrganizationBLL(db);
            buildOrganizationVM = new BuildOrganizationBLL(organizationBLL);
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await buildOrganizationVM.BuildOrganizationPageVM();
            return View(model);
        }
        [HttpGet]
        public IActionResult AddOrg()
        {
            return View();
        }

        [HttpPost]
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

                var orgs = await organizationBLL.getOrgByNameAsync(viewModel.newOrg.Name);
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
                    CreatedAt = DateTime.UtcNow
                };

                await organizationBLL.AddOrganizationAsync(organization);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
        [HttpGet]
        public IActionResult DeleteOrg()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> DeleteOrgAsync(int organizationId)
        {
            try
            {
                await organizationBLL.DeleteOrganizationAsync(organizationId);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
