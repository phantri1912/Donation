using CharityDonation.Services;
using CharityDonation.Data;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        public readonly GrabTuThienContext db;
        private readonly DonateHistoryBLL donateHistoryBLL;
        private readonly ILogger<HomeController> logger; // Renamed field to avoid ambiguity

        public HomeController(GrabTuThienContext context)
        {
            db = context;
            donateHistoryBLL = new DonateHistoryBLL(db);
            this.logger = logger; // Updated to match the renamed field
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var models = await donateHistoryBLL.GetAllDonationsAsync();
            return View(models);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Error()
        {
            var models = await donateHistoryBLL.GetAllDonationsAsync();
            return View(models);
        }
    }
}
