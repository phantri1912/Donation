using CharityDonation.Data;
using CharityDonation.Data.Models;
using CharityDonation.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CharityDonation.Areas.User.Controllers
{
    [Area("User")]
    [Route("User/[controller]/[action]")]
    public class AccountController : Controller
    {
        private readonly GrabTuThienContext _context;
        private const string AuthScheme = "MyCookieAuth";

        public AccountController(GrabTuThienContext context)
        {
            _context = context;
        }

        // ---------------- LOGIN ----------------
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

            var user = await _context.UserAccounts
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Sai email hoặc mật khẩu.");
                return View(model);
            }

            // ✅ Lấy danh sách role name
            var roles = user.UserRoles.Select(ur => ur.Role.RoleName).ToList();

            // ✅ Tạo claims
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email)
            };

            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            // ✅ Tạo ClaimsIdentity
            var identity = new ClaimsIdentity(claims, AuthScheme);
            await HttpContext.SignInAsync(AuthScheme, new ClaimsPrincipal(identity));

            // ✅ Điều hướng theo quyền
            if (roles.Contains("Admin"))
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            return RedirectToAction("Index", "Home", new { area = "User" });
        }

        // ---------------- REGISTER ----------------
        [HttpGet]
        public IActionResult Register() => View(new RegisterViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            bool emailExists = await _context.UserAccounts.AnyAsync(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
                return View(model);
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.Password);

            var newUser = new UserAccount
            {
                FullName = model.FullName,
                Email = model.Email,
                PasswordHash = hashedPassword,
                CreatedAt = DateTime.Now,
                Address = model.Address,
                Phone = model.Phone,
                Wallet = 0
            };
            _context.UserAccounts.Add(newUser);
            await _context.SaveChangesAsync();
            // ✅ Gán role mặc định là "User"
            var userRole = new UserRole
            {
                UserId = newUser.UserId,
                RoleId = 1, // Giả sử RoleId 2 là "User"
            }; 
            _context.UserRoles.Add(userRole);

            
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        // ---------------- LOGOUT ----------------
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(AuthScheme);
            TempData["Success"] = "Đăng xuất thành công!";
            return RedirectToAction("Login");
        }

        // ---------------- ACCESS DENIED ----------------
        [HttpGet]
        public IActionResult AccessDenied()
        {
            var roles = User.Claims.Where(c => c.Type == ClaimTypes.Role)
                                   .Select(c => c.Value);
            return Content($"Bạn không có quyền truy cập. Roles: {string.Join(", ", roles)}");
        }
    }
}
