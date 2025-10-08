using Donation.Areas.User.ViewModels;
using Donation.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Donation.Areas.User.Controllers
{
    [Area("User")]
    [Route("User/[controller]/[action]")]
    public class AccountController : Controller
    {
        private readonly GrabTuThienContext _context;
        private const string AuthScheme = "MyCookieAuth"; // 👈 đồng bộ scheme

        public AccountController(GrabTuThienContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Sai email hoặc mật khẩu.");
                return View(model);
            }

            // ⚡ Tạo claims
            // ⚡ Tạo claims
            var claims = new List<Claim>
{
    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
    new Claim(ClaimTypes.Name, user.FullName),
    new Claim(ClaimTypes.Email, user.Email),
    new Claim(ClaimTypes.Role, (user.Role ?? "User").Trim()) // 👈 fix ở đây
};


            // ⚡ ClaimsIdentity
            var claimsIdentity = new ClaimsIdentity(claims, AuthScheme);

            // ✅ Đăng nhập (gọn)
            await HttpContext.SignInAsync(AuthScheme, new ClaimsPrincipal(claimsIdentity));

            // Redirect theo role
            if ((user.Role ?? "User") == "Admin")
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            return RedirectToAction("Index", "User", new { area = "User" });
        }

        [HttpGet]
        public IActionResult Register() => View(new RegisterViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            bool emailExists = await _context.Users.AnyAsync(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
                return View(model);
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.Password);

            var newUser = new Models.User
            {
                FullName = model.FullName,
                Email = model.Email,
                PasswordHash = hashedPassword,
                Role = "User",
                CreateAt = DateTime.Now,
                Address = model.Address,
                Phone = model.Phone,
                Wallet = 0
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(AuthScheme);
            TempData["Success"] = "Đăng xuất thành công!";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            var identity = User.Identity as ClaimsIdentity;

            Console.WriteLine("RoleClaimType = " + identity?.RoleClaimType);

            foreach (var claim in User.Claims)
            {
                Console.WriteLine($"Type: {claim.Type}, Value: '{claim.Value}'");
            }

            bool isInRole = User.IsInRole("User");
            bool hasRoleClaim = User.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value == "User");

            return Content($"IsInRole(User)? {isInRole}, hasRoleClaim? {hasRoleClaim}");
        }
    }
}
