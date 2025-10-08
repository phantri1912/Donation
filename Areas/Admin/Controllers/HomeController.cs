using System.Diagnostics;
using Donation.Models;
using Microsoft.AspNetCore.Mvc;

namespace Donation.Areas.Admin.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> logger; // Renamed field to avoid ambiguity

        public HomeController(ILogger<HomeController> logger)
        {
            this.logger = logger; // Updated to match the renamed field
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
