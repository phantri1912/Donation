using CharityDonation.Data;
using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CharityDonation.Controllers
{
    public class AccountController : Controller
    {
        public readonly GrabTuThienContext db;
        public AccountController(GrabTuThienContext _context)
        {
            db = _context;
        }
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Index(AccountVM viewModel)
        {
            return View();
        }
    }
}
