using Microsoft.AspNetCore.Mvc;
using Donation.Data;
using Donation.Services;

namespace Donation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : Controller
    {
        public readonly GrabTuThienContext db;
        private readonly DonateHistoryBLL donateHistoryBLL;

        public HomeController(GrabTuThienContext context)
        {
            db = context;
            donateHistoryBLL = new DonateHistoryBLL(db);
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var models = await donateHistoryBLL.GetAllDonationsAsync();
            return View(models);
        }
    }
}
