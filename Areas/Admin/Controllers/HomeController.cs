using System.Diagnostics;
using CharityDonation.Data.Models;
using CharityDonation.Services;
using CharityDonation.Data;
using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : Controller
    {
        public readonly GrabTuThienContext db;
        public readonly ProjectBLL projectBLL;
        public readonly ProjectTypeBLL projectTypeBLL;
        public readonly OrganizationBLL organizationBLL;
        public readonly ProjectStatusBLL projectStatusBLL;
        public readonly BuildProjectVM buildProjectVM;

        public HomeController(GrabTuThienContext context)
        {
            db = context;
            projectBLL = new ProjectBLL(db);
            projectTypeBLL = new ProjectTypeBLL(db);
            organizationBLL = new OrganizationBLL(db);
            projectStatusBLL = new ProjectStatusBLL(db);
            buildProjectVM = new BuildProjectVM(projectBLL, projectTypeBLL, organizationBLL, projectStatusBLL);
        }

        public async Task<IActionResult> Index()
        {
            var model = await buildProjectVM.BuildProjectPageVM();
            return View(model);
        }
    }
}
