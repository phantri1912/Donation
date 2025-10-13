using CharityDonation.Data;
using CharityDonation.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CharityDonation.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DonateHistoryController : Controller
    {
        private readonly GrabTuThienContext _context;
        private readonly DonateHistoryBLL donateHistoryBLL;
        public DonateHistoryController(GrabTuThienContext context)
        {
            _context = context;
            donateHistoryBLL = new DonateHistoryBLL(_context);
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var models = await donateHistoryBLL.GetAllDonationsAsync();
            return View(models);
        }
    }
}
