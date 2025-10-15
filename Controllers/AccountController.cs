
using Donation.Models;
using Donation.ViewModel; // Namespace ViewModels của bạn
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using System.Collections.Generic;
using System.Linq;
using BCrypt.Net;
using Donation.Data; // Thư viện Băm Mật khẩu

namespace Donation.Controllers
{
    public class AccountController : Controller
    {
        private readonly GrabTuThienContext _context;

        // Dependency Injection cho Database Context
        public AccountController(GrabTuThienContext context)
        {
            _context = context;
        }

        // =======================================================
        // ĐĂNG NHẬP (LOGIN)
        // =======================================================
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Tìm kiếm User bằng Email (Sử dụng DbSet chính xác: UserAccounts)
                var user = await _context.UserAccounts
                    .Include(u => u.UserRoles) // Bao gồm quan hệ UserRole
                    .ThenInclude(ur => ur.Role) // Bao gồm thông tin Role
                    .FirstOrDefaultAsync(u => u.Email == model.Email);

                // 2. Kiểm tra tồn tại và xác thực mật khẩu
                if (user != null && BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
                {
                    // Lấy Role đầu tiên của User
                    var roleName = user.UserRoles.FirstOrDefault()?.Role.RoleName ?? "User";

                    // 3. Tạo Claims (Thông tin xác thực)
                    var claims = new List<Claim>
                    {
                        // Sửa thành user.UserId (tên thuộc tính trong Model của bạn)
                        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                        new Claim(ClaimTypes.Name, user.FullName),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Role, roleName) // Thêm Role Claim
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, "Cookies");
                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = model.RememberMe,
                        ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : (DateTimeOffset?)null
                    };

                    // 4. Đăng nhập người dùng (Tạo Authentication Cookie)
                    await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(claimsIdentity), authProperties);

                    // 5. Chuyển hướng dựa trên Role
                    if (roleName == "Admin")
                    {
                        // Chuyển hướng đến Admin Area
                        return RedirectToAction("Index", "Home", new { Area = "Admin" });
                    }
                    //return RedirectToAction("Index", "Account");
                    return RedirectToAction("Index", "Inbox", new { area = "User" }); // Chuyển hướng User thường
                }

                ModelState.AddModelError(string.Empty, "Tài khoản hoặc mật khẩu không đúng.");
            }

            return View(model);
        }

        // =======================================================
        // ĐĂNG KÝ (REGISTER)
        // =======================================================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Kiểm tra Email đã tồn tại (Sử dụng DbSet chính xác: UserAccounts)
                if (await _context.UserAccounts.AnyAsync(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email này đã được đăng ký.");
                    return View(model);
                }

                // 2. Băm mật khẩu
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.Password);

                // 3. Tạo đối tượng UserAccount mới
                var newUser = new UserAccount
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    PasswordHash = hashedPassword,
                    // Dùng DateTime.UtcNow thay vì SYSUTCDATETIME() để nhất quán trong C#
                    CreatedAt = DateTime.UtcNow,
                };

                _context.UserAccounts.Add(newUser);
                await _context.SaveChangesAsync();

                // 4. Gán Role mặc định ('User')
                // (Sử dụng DbSet chính xác: Roles)
                var userRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "User");
                if (userRole != null)
                {
                    // Sử dụng DbSet chính xác: UserRoles
                    _context.UserRoles.Add(new UserRole
                    {
                        UserId = newUser.UserId, // Dùng UserId
                        RoleId = userRole.RoleId, // Dùng RoleId
                        AssignedAt = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }

            return View(model);
        }

        // =======================================================
        // ĐĂNG XUẤT (LOGOUT)
        // =======================================================

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("Cookies");
            return RedirectToAction("Index", "Home");
        }
    }
}
