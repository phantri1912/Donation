using Donation.ViewModels;
using Donation.Data;
using Donation.Data.Models;
using Donation.Services;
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
        private readonly EmailService _emailService;
        private const string AuthScheme = "MyCookieAuth";

        public AccountController(GrabTuThienContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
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

            // ✅ Tạo mã OTP 6 số
            var otp = new Random().Next(100000, 999999).ToString();

            // ✅ Lưu dữ liệu tạm vào Session
            HttpContext.Session.SetString("PendingFullName", model.FullName);
            HttpContext.Session.SetString("PendingEmail", model.Email);
            HttpContext.Session.SetString("PendingPassword", model.Password);
            HttpContext.Session.SetString("PendingAddress", model.Address ?? "");
            HttpContext.Session.SetString("PendingPhone", model.Phone ?? "");
            HttpContext.Session.SetString("PendingOTP", otp);
            HttpContext.Session.SetString("OTPCreatedAt", DateTime.Now.ToString());

            // ✅ Gửi email chứa OTP
            await _emailService.SendEmailAsync(
                model.Email,
                "Mã xác nhận đăng ký Charity Donation",
                $"<p>Xin chào {model.FullName},</p><p>Mã xác nhận của bạn là: <b>{otp}</b></p><p>Mã có hiệu lực trong 5 phút.</p>"
            );

            return RedirectToAction("ConfirmEmail");
        }

        // ---------------- CONFIRM EMAIL ----------------
        [HttpGet]
        public IActionResult ConfirmEmail()
        {
            return View(new ConfirmEmailViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailViewModel model)
        {
            var storedOtp = HttpContext.Session.GetString("PendingOTP");
            var email = HttpContext.Session.GetString("PendingEmail");
            var createdAt = HttpContext.Session.GetString("OTPCreatedAt");

            if (storedOtp == null || email == null || createdAt == null)
            {
                TempData["Error"] = "Phiên xác nhận đã hết hạn. Vui lòng đăng ký lại.";
                return RedirectToAction("Register");
            }

            // ✅ Kiểm tra hết hạn (5 phút)
            if (DateTime.TryParse(createdAt, out var otpTime))
            {
                if (DateTime.Now - otpTime > TimeSpan.FromMinutes(5))
                {
                    TempData["Error"] = "Mã xác nhận đã hết hạn. Vui lòng đăng ký lại.";
                    HttpContext.Session.Clear();
                    return RedirectToAction("Register");
                }
            }

            // ✅ Kiểm tra OTP
            if (model.Code != storedOtp)
            {
                ModelState.AddModelError("Code", "Mã xác nhận không đúng.");
                return View(model);
            }

            // ✅ Tạo user thật trong DB
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(HttpContext.Session.GetString("PendingPassword"));

            var newUser = new UserAccount
            {
                FullName = HttpContext.Session.GetString("PendingFullName"),
                Email = email,
                PasswordHash = hashedPassword,
                CreatedAt = DateTime.Now,
                Address = HttpContext.Session.GetString("PendingAddress"),
                Phone = HttpContext.Session.GetString("PendingPhone"),
                Wallet = 0
            };
            _context.UserAccounts.Add(newUser);
            await _context.SaveChangesAsync();

            // ✅ Gán role mặc định "User"
            var userRole = new UserRole
            {
                UserId = newUser.UserId,
                RoleId = 1
            };
            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();

            HttpContext.Session.Clear();

            TempData["Success"] = "Xác nhận thành công! Bạn có thể đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendEmail()
        {
            var email = HttpContext.Session.GetString("PendingEmail");
            var fullName = HttpContext.Session.GetString("PendingFullName");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(fullName))
            {
                TempData["Error"] = "Phiên xác nhận không tồn tại. Vui lòng đăng ký lại.";
                return RedirectToAction("Register");
            }

            // ✅ Sinh lại mã OTP mới
            var newOtp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("PendingOTP", newOtp);
            HttpContext.Session.SetString("OTPCreatedAt", DateTime.Now.ToString());

            // ✅ Gửi lại email
            await _emailService.SendEmailAsync(
                email,
                "Mã xác nhận đăng ký Charity Donation (Gửi lại)",
                $"<p>Xin chào {fullName},</p><p>Mã xác nhận mới của bạn là: <b>{newOtp}</b></p><p>Mã có hiệu lực trong 5 phút.</p>"
            );

            TempData["Success"] = "Mã xác nhận mới đã được gửi đến email của bạn.";
            return RedirectToAction("ConfirmEmail");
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

            var roles = user.UserRoles.Select(ur => ur.Role.RoleName).ToList();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email)
            };

            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var identity = new ClaimsIdentity(claims, AuthScheme);
            await HttpContext.SignInAsync(AuthScheme, new ClaimsPrincipal(identity));

            if (roles.Contains("Admin"))
                return RedirectToAction("Index", "Home", new { area = "Admin" });

            return RedirectToAction("Index", "User", new { area = "User" });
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
            var roles = User.Claims.Where(c => c.Type == ClaimTypes.Role)
                                   .Select(c => c.Value);
            return Content($"Bạn không có quyền truy cập. Roles: {string.Join(", ", roles)}");
        }
    }
}
