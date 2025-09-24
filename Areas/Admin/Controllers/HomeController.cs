using System.Diagnostics;
using Donation.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace Donation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
