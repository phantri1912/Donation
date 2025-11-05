using Donation.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Donation.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StatisticController : Controller
    {
        private readonly GrabTuThienContext db;
        public StatisticController(GrabTuThienContext _context)
        {
            db = _context;
        }
        [HttpGet]
        public IActionResult DonationByMonth()
        {
            // Explicitly specify the namespace to resolve ambiguity
            var data = db.Donations
            .AsEnumerable()
            .GroupBy(d => new { d.CreatedAt.Year, d.CreatedAt.Month })
            .Select(g => new
            {
                Month = $"{g.Key.Month}/{g.Key.Year}",
                TotalAmount = g.Sum(x => x.Amount)
            })
            .OrderBy(g => g.Month)
            .ToList();

            ViewBag.Months = data.Select(x => x.Month).ToList();
            ViewBag.Totals = data.Select(x => x.TotalAmount).ToList();

            return View();
        }
    }
}
