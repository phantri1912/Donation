using Donation.ViewModels;
using Donation.Data;
using Donation.Services;
using Microsoft.AspNetCore.Mvc;

namespace Donation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly GrabTuThienContext _context;
        public UserAccountBLL userAccountBLL;
        public AccountController(GrabTuThienContext context)
        {
            _context = context;
            userAccountBLL = new UserAccountBLL(_context);
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var accounts = await userAccountBLL.GetAllAccountAsync();
            return View(accounts);
        }
    }
}
