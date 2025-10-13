using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using CharityDonation.Data;
using CharityDonation.Data.Models;
using PayPalCheckoutSdk.Core;
using PayPalCheckoutSdk.Orders;
using PayPalHttp;
using Microsoft.EntityFrameworkCore;

namespace CharityDonation.Areas.User.Controllers
{
    [Area("User")]
    [Authorize(Roles = "User")]
    [Route("User/[controller]/[action]")]
    public class PaymentController : Controller
    {
        private readonly IConfiguration _config;
        private readonly GrabTuThienContext _context;

        public PaymentController(IConfiguration config, GrabTuThienContext context)
        {
            _config = config;
            _context = context;
        }

        private PayPalHttpClient GetClient()
        {
            PayPalEnvironment environment = _config["PayPal:Mode"] == "sandbox"
                ? new SandboxEnvironment(_config["PayPal:ClientId"], _config["PayPal:Secret"])
                : new LiveEnvironment(_config["PayPal:ClientId"], _config["PayPal:Secret"]);

            return new PayPalHttpClient(environment);
        }

        #region Donate bằng ví
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DonateToProject(int projectId, decimal amount, bool anonymous)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để quyên góp từ ví.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            int userId = int.Parse(userIdClaim);
            var user = await _context.UserAccounts.FindAsync(userId);
            var project = await _context.Projects.FindAsync(projectId);
            if (project == null || user == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy user hoặc dự án.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            if (user.Wallet < amount)
            {
                TempData["ErrorMessage"] = "Ví của bạn không đủ tiền để quyên góp.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            user.Wallet -= amount;
            project.TotalDonated += amount;

            var donationRecord = new Data.Models.DonationMoney
            {
                ProjectId = projectId,
                UserId = userId,
                Amount = amount,
                CreatedAt = DateTime.Now,
                PayPalTransactionId = Guid.NewGuid().ToString()
            };

            _context.DonationMoneys.Add(donationRecord);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Quyên góp thành công!";
            return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
        }
        #endregion

        #region Donate PayPal
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DonateWithPayPal(int projectId, decimal amount)
        {
            var client = GetClient();

            var orderRequest = new OrdersCreateRequest();
            orderRequest.Prefer("return=representation");
            orderRequest.RequestBody(new OrderRequest
            {
                CheckoutPaymentIntent = "CAPTURE",
                PurchaseUnits = new List<PurchaseUnitRequest>
                {
                    new PurchaseUnitRequest
                    {
                        AmountWithBreakdown = new AmountWithBreakdown
                        {
                            CurrencyCode = "USD",
                            Value = (amount / 24000).ToString("F2") // VNĐ → USD
                        }
                    }
                },
                ApplicationContext = new ApplicationContext
                {
                    ReturnUrl = Url.Action("DonatePayPalSuccess", "Payment", new { area = "User", projectId, amount }, Request.Scheme),
                    CancelUrl = Url.Action("Cancel", "Payment", new { area = "User" }, Request.Scheme)
                }
            });

            var response = await client.Execute(orderRequest);
            var result = response.Result<PayPalCheckoutSdk.Orders.Order>();
            var approvalLink = result.Links.First(x => x.Rel == "approve").Href;

            return Redirect(approvalLink);
        }

        [AllowAnonymous]
        public async Task<IActionResult> DonatePayPalSuccess(string token, int projectId, decimal amount)
        {
            var client = GetClient();
            var request = new OrdersCaptureRequest(token);
            request.RequestBody(new OrderActionRequest());
            var response = await client.Execute(request);
            var result = response.Result<PayPalCheckoutSdk.Orders.Order>();

            if (result.Status == "COMPLETED")
            {
                bool exists = await _context.DonationMoneys.AnyAsync(d => d.PayPalTransactionId == token);
                if (exists)
                {
                    TempData["ErrorMessage"] = "Giao dịch đã được xử lý trước đó.";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                int? userId = string.IsNullOrEmpty(userIdClaim) ? (int?)null : int.Parse(userIdClaim);

                var donationRecord = new DonationMoney
                {
                    ProjectId = projectId,
                    UserId = userId ?? 0,
                    Amount = amount,
                    CreatedAt = DateTime.Now,
                    PayPalTransactionId = token
                };

                var project = await _context.Projects.FindAsync(projectId);
                if (project != null)
                    project.TotalDonated += amount;

                _context.DonationMoneys.Add(donationRecord);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Donate thành công qua PayPal!";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            TempData["ErrorMessage"] = "Thanh toán thất bại.";
            return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
        }
        #endregion

        #region Deposit PayPal (nạp tiền ví)
        [HttpGet]
        public async Task<IActionResult> Deposit()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để nạp tiền.";
                return RedirectToAction("Login", "Account", new { area = "" });
            }

            int userId = int.Parse(userIdClaim);
            var user = await _context.UserAccounts.FindAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy user.";
                return RedirectToAction("Login", "Account", new { area = "" });
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DepositWithPayPal(decimal amount)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để nạp tiền.";
                return RedirectToAction("Login", "Account", new { area = "" });
            }

            int userId = int.Parse(userIdClaim);

            var client = GetClient();

            var orderRequest = new OrdersCreateRequest();
            orderRequest.Prefer("return=representation");
            orderRequest.RequestBody(new OrderRequest
            {
                CheckoutPaymentIntent = "CAPTURE",
                PurchaseUnits = new List<PurchaseUnitRequest>
                {
                    new PurchaseUnitRequest
                    {
                        AmountWithBreakdown = new AmountWithBreakdown
                        {
                            CurrencyCode = "USD",
                            Value = (amount / 24000).ToString("F2")
                        }
                    }
                },
                ApplicationContext = new ApplicationContext
                {
                    ReturnUrl = Url.Action("DepositSuccess", "Payment", new { area = "User", userId, amount }, Request.Scheme),
                    CancelUrl = Url.Action("Cancel", "Payment", new { area = "User" }, Request.Scheme)
                }
            });

            var response = await client.Execute(orderRequest);
            var result = response.Result<PayPalCheckoutSdk.Orders.Order>();
            var approvalLink = result.Links.First(x => x.Rel == "approve").Href;

            return Redirect(approvalLink);
        }

        [AllowAnonymous]
        public async Task<IActionResult> DepositSuccess(string token, int userId, decimal amount)
        {
            var client = GetClient();
            var request = new OrdersCaptureRequest(token);
            request.RequestBody(new OrderActionRequest());

            var response = await client.Execute(request);
            var result = response.Result<PayPalCheckoutSdk.Orders.Order>();

            if (result.Status == "COMPLETED")
            {
                bool exists = await _context.Deposits.AnyAsync(d => d.PayPalTransactionId == token);
                if (exists)
                {
                    TempData["ErrorMessage"] = "Giao dịch đã được xử lý trước đó.";
                    return RedirectToAction("Deposit");
                }

                var user = await _context.UserAccounts.FindAsync(userId);
                if (user != null)
                {
                    user.Wallet = user.Wallet + amount;

                    var depositRecord = new Deposit
                    {
                        UserId = userId,
                        Amount = amount,
                        CreatedAt = DateTime.Now,
                        PayPalTransactionId = token
                    };

                    _context.Deposits.Add(depositRecord);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Bạn đã nạp {amount:N0} VNĐ vào ví thành công!";
                    return RedirectToAction("Deposit");
                }

                TempData["ErrorMessage"] = "User không tồn tại, nạp tiền thất bại!";
                return RedirectToAction("Deposit");
            }

            TempData["ErrorMessage"] = "Thanh toán thất bại.";
            return RedirectToAction("Deposit");
        }
        #endregion

        [AllowAnonymous]
        public IActionResult Cancel()
        {
            TempData["ErrorMessage"] = "Thanh toán đã bị hủy.";
            return RedirectToAction("Deposit");
        }
    }
}
