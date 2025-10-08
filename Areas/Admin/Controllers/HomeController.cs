using CharityDonation.Services;
using CharityDonation.Data;
using Microsoft.AspNetCore.Mvc;

namespace CharityDonation.Areas.Admin.Controllers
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
