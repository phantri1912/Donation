using Donation.Data;
using Donation.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
namespace Donation.Areas.User.Controllers
{
    [Area("User")]
    [Route("User/[controller]/[action]")]
    [Authorize(Roles = "User")]
    public class UserController : Controller
    {
        private readonly GrabTuThienContext _context;

        public UserController(GrabTuThienContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return RedirectToAction("Login", "Account", new { area = "User" });

            if (!int.TryParse(userIdClaim.Value, out int userId))
                return BadRequest("UserId không hợp lệ.");

            // Truy vấn user trong DB
            var user = await _context.UserAccounts.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return NotFound();

            return View(user);
        }


        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Đăng xuất thành công!";
            return RedirectToAction("Login");
        }
        [HttpGet]
        public async Task<IActionResult> LSGD()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdClaim.Value);

            // LSGD Nạp tiền
            var donations = await _context.DonationMoneys
                .Where(d => d.UserId == userId)
                .Include(d => d.Project)
                .Select(d => new LSGDVM
                {
                    TransactionId = d.DonationId,
                    PayPalTransactionId = d.PayPalTransactionId,
                    ProjectName = d.Project.ProjectName,
                    Amount = d.Amount,
                    CreatedAt = d.CreatedAt,
                    Type = "NẠP"
                })
                .ToListAsync();

            // LSGD Rút tiền
            var payouts = await _context.Payouts
                .Where(p => p.UserId == userId)
                .Select(p => new LSGDVM
                {
                    TransactionId = p.PayoutId,
                    PayPalTransactionId = p.PayPalPayoutId,
                    ProjectName = "Rút tiền",   // Không liên quan dự án
                    Amount = p.Amount * -1* 24000,     // âm để phân biệt
                    CreatedAt = p.CreatedAtUtc,
                    Type = "RÚT"
                })
                .ToListAsync();

            // Gộp vào danh sách chung
            var LSGD = donations
                .Concat(payouts)
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return View(LSGD);
        }

    }
}
