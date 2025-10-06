using CharityDonation.ViewModels;
using CharityDonation.Data.Models;
using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrgController : Controller
    {
        private readonly GrabTuThienContext db;
        private readonly OrganizationBLL organizationBLL;
        private readonly BuildOrganizationVM buildOrganizationVM;
        public OrgController(GrabTuThienContext _context)
        {
            db = _context;
            organizationBLL = new OrganizationBLL(db);
            buildOrganizationVM = new BuildOrganizationVM(organizationBLL);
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
        public async Task<IActionResult> AddOrgAsync(OrganizationVM viewModel)
        {
            try
            {
                if (viewModel.Name == null || viewModel.Address == null || viewModel.Phone == null || viewModel.Email == null)
                {
                    ViewBag.Error = "Vui lòng nhập đầy đủ thông tin";
                    return View("AddOrg");
                }
                var orgs = await organizationBLL.getOrgByNameAsync(viewModel.Name);
                if (orgs != null)
                {
                    ViewBag.Error = "Tổ chức đã tồn tại";
                    return View("AddOrg");
                }
                Organization organization = new Organization()
                {
                    Name = viewModel.Name,
                    Address = viewModel.Address,
                    Phone = viewModel.Phone,
                    Email = viewModel.Email,
                    Logo = viewModel.Logo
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
