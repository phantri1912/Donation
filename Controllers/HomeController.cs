using System.Diagnostics;

using CharityDonation.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace CharityDonation.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }
    }
}
