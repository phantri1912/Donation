using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Donation.Data;
using Donation.Data.Models;
using PayPalCheckoutSdk.Core;
using PayPalCheckoutSdk.Orders;
using PayPalHttp;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
// Aliases to avoid ambiguous reference with PayPalHttp
using NetHttp = System.Net.Http;
using NetJson = System.Text.Json;
using NetHeaders = System.Net.Http.Headers;
using System.Text;

namespace Donation.Areas.User.Controllers
{
    [Area("User")]
    [Authorize(Roles = "User")]
    [Route("User/[controller]/[action]")]
    public class PaymentController : Controller
    {
        private readonly IConfiguration _config;
        private readonly GrabTuThienContext _context;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(IConfiguration config, GrabTuThienContext context, ILogger<PaymentController> logger)
        {
            _config = config;
            _context = context;
            _logger = logger;
        }

        private PayPalHttpClient GetClient()
        {
            var mode = _config["PayPal:Mode"] ?? "sandbox";
            var clientId = _config["PayPal:ClientId"];
            var secret = _config["PayPal:Secret"];

            PayPalEnvironment environment = mode.ToLower() == "sandbox"
                ? new SandboxEnvironment(clientId, secret)
                : new LiveEnvironment(clientId, secret);

            return new PayPalHttpClient(environment);
        }

        private decimal GetVndToUsdRate()
        {
            // Lấy từ cấu hình, fallback 24000
            var raw = _config["Exchange:VNDToUSD"] ?? "24000";
            if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate) && rate > 0)
                return rate;
            return 24000m;
        }

        #region Donate bằng ví (wallet)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DonateToProject(int projectId, decimal amount, bool anonymous)
        {
            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền không hợp lệ.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập để quyên góp từ ví.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            int userId = int.Parse(userIdClaim);
            var user = await _context.UserAccounts.FindAsync(userId);
            var project = await _context.Projects.FindAsync(projectId);
            if (project == null || user == null || project.ProjectStatusId !=2)
            {
                TempData["ErrorMessage"] = "Không tìm thấy user hoặc dự án.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            if (user.Wallet < amount)
            {
                TempData["ErrorMessage"] = "Ví của bạn không đủ tiền để quyên góp.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            using var trx = await _context.Database.BeginTransactionAsync();
            try
            {
                user.Wallet -= amount;
                project.TotalDonated += amount;

                var donationRecord = new DonationMoney
                {
                    ProjectId = projectId,
                    UserId = userId,
                    Amount = amount,
                    CreatedAt = DateTime.UtcNow,
                    PayPalTransactionId = Guid.NewGuid().ToString() // local id for wallet donation
                };
                if(project.TotalDonated>=project.Fund)
                {
                    project.ProjectStatusId = 7;
                }
                _context.DonationMoneys.Add(donationRecord);
                await _context.SaveChangesAsync();
                await trx.CommitAsync();

                TempData["SuccessMessage"] = "Quyên góp thành công!";
            }
            catch (Exception ex)
            {
                await trx.RollbackAsync();
                _logger.LogError(ex, "DonateToProject failed for user {UserId} project {ProjectId}", userId, projectId);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi quyên góp. Vui lòng thử lại.";
            }

            return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
        }
        #endregion

        #region Donate PayPal (tạo pending order -> redirect PayPal)
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DonateWithPayPal(int projectId, decimal amount)
        {
            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền không hợp lệ.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            var project = await _context.Projects.FindAsync(projectId);
            if (project == null|| project.ProjectStatusId != 2)
            {
                TempData["ErrorMessage"] = "Không tìm thấy dự án.";
                return RedirectToAction("Index", "Home");
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int? userId = string.IsNullOrEmpty(userIdClaim) ? null : int.Parse(userIdClaim);

            var rate = GetVndToUsdRate();
            var amountUsd = Math.Round(amount / rate, 2, MidpointRounding.AwayFromZero);

            // tạo pending order
            var order = new PaymentOrder
            {
                UserId = userId,
                ProjectId = projectId,
                AmountVND = amount,
                AmountUSD = amountUsd,
                Purpose = "Donate",
                Status = "Pending",
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.PaymentOrders.Add(order);
            await _context.SaveChangesAsync();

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
                            Value = amountUsd.ToString("F2", CultureInfo.InvariantCulture)
                        }
                    }
                },
                ApplicationContext = new ApplicationContext
                {
                    // chỉ truyền localOrderId (không truyền amount/userId)
                    ReturnUrl = Url.Action("DonatePayPalSuccess", "Payment", new { area = "User", localOrderId = order.Id }, Request.Scheme),
                    CancelUrl = Url.Action("Cancel", "Payment", new { area = "User", localOrderId = order.Id }, Request.Scheme)
                }
            });

            try
            {
                var response = await client.Execute(orderRequest);
                var result = response.Result<PayPalCheckoutSdk.Orders.Order>();

                order.PayPalOrderId = result.Id;
                await _context.SaveChangesAsync();

                var approvalLink = result.Links?.FirstOrDefault(x => x.Rel == "approve")?.Href;
                if (string.IsNullOrEmpty(approvalLink))
                {
                    _logger.LogWarning("No approval link from PayPal for localOrderId {OrderId}", order.Id);
                    TempData["ErrorMessage"] = "Không thể khởi tạo thanh toán PayPal. Vui lòng thử lại.";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
                }

                return Redirect(approvalLink);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating PayPal order for localOrderId {OrderId}", order.Id);
                TempData["ErrorMessage"] = "Có lỗi khi khởi tạo thanh toán. Vui lòng thử lại.";
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }
        }

        [AllowAnonymous]
        public async Task<IActionResult> DonatePayPalSuccess(string token, int localOrderId)
        {
            // token = PayPal order id
            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Thanh toán không hợp lệ.";
                return RedirectToAction("Index", "Home");
            }

            var order = await _context.PaymentOrders.FindAsync(localOrderId);
            if (order == null)
            {
                _logger.LogWarning("DonatePayPalSuccess: local order {LocalOrderId} not found", localOrderId);
                TempData["ErrorMessage"] = "Không tìm thấy giao dịch.";
                return RedirectToAction("Index", "Home");
            }

            if (order.Status == "Completed")
            {
                TempData["SuccessMessage"] = "Giao dịch đã được xử lý trước đó.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
            }

            // ensure PayPalOrderId matches token
            if (!string.IsNullOrEmpty(order.PayPalOrderId) && order.PayPalOrderId != token)
            {
                _logger.LogWarning("Token mismatch for localOrder {LocalOrderId}: expected {Expected} got {Token}", localOrderId, order.PayPalOrderId, token);
                TempData["ErrorMessage"] = "Giao dịch có vấn đề. Vui lòng liên hệ quản trị.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
            }

            var client = GetClient();
            var captureRequest = new OrdersCaptureRequest(token);
            captureRequest.RequestBody(new OrderActionRequest());

            try
            {
                var response = await client.Execute(captureRequest);
                var result = response.Result<PayPalCheckoutSdk.Orders.Order>();

                // check capture status and amount
                var capture = result?.PurchaseUnits?
                                    .SelectMany(pu => pu.Payments?.Captures ?? new List<Capture>()) // may be null
                                    .FirstOrDefault();

                if (capture == null)
                {
                    _logger.LogWarning("No capture info in PayPal response for token {Token}", token);
                    TempData["ErrorMessage"] = "Không nhận được thông tin thanh toán từ PayPal.";
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
                }

                var capturedValueStr = capture.Amount?.Value;
                var capturedCurrency = capture.Amount?.CurrencyCode;
                if (!decimal.TryParse(capturedValueStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var capturedUsd))
                {
                    _logger.LogWarning("Unable to parse captured amount {CapturedValue} for token {Token}", capturedValueStr, token);
                    TempData["ErrorMessage"] = "Thanh toán không hợp lệ.";
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
                }

                // verify currency
                if (!string.Equals(capturedCurrency, "USD", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Unexpected currency {Currency} for token {Token}", capturedCurrency, token);
                    TempData["ErrorMessage"] = "Tiền tệ không hợp lệ.";
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
                }

                // verify amount (allow small rounding difference)
                var tolerance = 0.02m; // 2 cents tolerance
                if (Math.Abs(capturedUsd - order.AmountUSD) > tolerance)
                {
                    _logger.LogWarning("Captured USD {Captured} does not match expected USD {Expected} for localOrder {LocalOrderId}", capturedUsd, order.AmountUSD, order.Id);
                    // you may choose to mark as suspicious and hold, here we reject
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Số tiền thanh toán không khớp.";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
                }

                // Everything OK: commit DB changes in transaction
                using var trx = await _context.Database.BeginTransactionAsync();
                try
                {
                    order.Status = "Completed";
                    order.CompletedAtUtc = DateTime.UtcNow;
                    order.PayPalCaptureId = capture.Id;
                    order.PayPalOrderId = token;

                    // convert USD back to VND via rate used earlier (or recalc)
                    var rate = GetVndToUsdRate();
                    // We trust stored AmountVND as original amount
                    var project = await _context.Projects.FindAsync(order.ProjectId);
                    if (project != null)
                    {
                        project.TotalDonated += order.AmountVND;
                    }

                    var donation = new DonationMoney
                    {
                        ProjectId = order.ProjectId ?? 0,
                        UserId = order.UserId ?? 0,
                        Amount = order.AmountVND,
                        CreatedAt = DateTime.UtcNow,
                        PayPalTransactionId = token
                    };
                    if (project.TotalDonated >= project.Fund)
                    {
                        project.ProjectStatusId = 7;
                    }
                    _context.DonationMoneys.Add(donation);
                    await _context.SaveChangesAsync();
                    await trx.CommitAsync();

                    TempData["SuccessMessage"] = "Donate thành công qua PayPal!";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
                }
                catch (Exception ex)
                {
                    await trx.RollbackAsync();
                    _logger.LogError(ex, "Error finalizing donation for localOrder {LocalOrderId}", order.Id);
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi khi xử lý giao dịch. Vui lòng liên hệ quản trị.";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
                }
            }
            catch (HttpException httpEx)
            {
                _logger.LogError(httpEx, "PayPal capture failed for token {Token}", token);
                TempData["ErrorMessage"] = "Thanh toán thất bại khi xác nhận với PayPal.";
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing DonatePayPalSuccess token {Token}", token);
                TempData["ErrorMessage"] = "Có lỗi nội bộ.";
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Project", new { area = "Project", id = order.ProjectId });
            }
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

            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền không hợp lệ.";
                return RedirectToAction("Deposit");
            }

            var user = await _context.UserAccounts.FindAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User không tồn tại.";
                return RedirectToAction("Deposit");
            }

            var rate = GetVndToUsdRate();
            var amountUsd = Math.Round(amount / rate, 2, MidpointRounding.AwayFromZero);

            var order = new PaymentOrder
            {
                UserId = userId,
                ProjectId = null,
                AmountVND = amount,
                AmountUSD = amountUsd,
                Purpose = "Deposit",
                Status = "Pending",
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.PaymentOrders.Add(order);
            await _context.SaveChangesAsync();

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
                            Value = amountUsd.ToString("F2", CultureInfo.InvariantCulture)
                        }
                    }
                },
                ApplicationContext = new ApplicationContext
                {
                    ReturnUrl = Url.Action("DepositSuccess", "Payment", new { area = "User", localOrderId = order.Id }, Request.Scheme),
                    CancelUrl = Url.Action("Cancel", "Payment", new { area = "User", localOrderId = order.Id }, Request.Scheme)
                }
            });

            try
            {
                var response = await client.Execute(orderRequest);
                var result = response.Result<PayPalCheckoutSdk.Orders.Order>();
                order.PayPalOrderId = result.Id;
                await _context.SaveChangesAsync();

                var approvalLink = result.Links?.FirstOrDefault(l => l.Rel == "approve")?.Href;
                if (string.IsNullOrEmpty(approvalLink))
                {
                    _logger.LogWarning("No approval link for Deposit localOrder {OrderId}", order.Id);
                    TempData["ErrorMessage"] = "Không thể khởi tạo thanh toán PayPal.";
                    return RedirectToAction("Deposit");
                }

                return Redirect(approvalLink);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating PayPal order for deposit localOrder {OrderId}", order.Id);
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                TempData["ErrorMessage"] = "Có lỗi khi khởi tạo thanh toán. Vui lòng thử lại.";
                return RedirectToAction("Deposit");
            }
        }

        [AllowAnonymous]
        public async Task<IActionResult> DepositSuccess(string token, int localOrderId)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Thanh toán không hợp lệ.";
                return RedirectToAction("Deposit");
            }

            var order = await _context.PaymentOrders.FindAsync(localOrderId);
            if (order == null)
            {
                _logger.LogWarning("DepositSuccess: local order {LocalOrderId} not found", localOrderId);
                TempData["ErrorMessage"] = "Không tìm thấy giao dịch.";
                return RedirectToAction("Deposit");
            }

            if (order.Status == "Completed")
            {
                TempData["SuccessMessage"] = "Giao dịch đã được xử lý trước đó.";
                return RedirectToAction("Deposit");
            }

            if (!string.IsNullOrEmpty(order.PayPalOrderId) && order.PayPalOrderId != token)
            {
                _logger.LogWarning("Deposit token mismatch for localOrder {LocalOrderId}", localOrderId);
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                TempData["ErrorMessage"] = "Giao dịch có vấn đề.";
                return RedirectToAction("Deposit");
            }

            var client = GetClient();
            var captureRequest = new OrdersCaptureRequest(token);
            captureRequest.RequestBody(new OrderActionRequest());

            try
            {
                var response = await client.Execute(captureRequest);
                var result = response.Result<PayPalCheckoutSdk.Orders.Order>();

                var capture = result?.PurchaseUnits?
                                    .SelectMany(pu => pu.Payments?.Captures ?? new List<Capture>())
                                    .FirstOrDefault();

                if (capture == null)
                {
                    _logger.LogWarning("No capture info for Deposit token {Token}", token);
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Không nhận được thông tin thanh toán từ PayPal.";
                    return RedirectToAction("Deposit");
                }

                var capturedValueStr = capture.Amount?.Value;
                var capturedCurrency = capture.Amount?.CurrencyCode;
                if (!decimal.TryParse(capturedValueStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var capturedUsd))
                {
                    _logger.LogWarning("Unable to parse captured amount {CapturedValue} for token {Token}", capturedValueStr, token);
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Thanh toán không hợp lệ.";
                    return RedirectToAction("Deposit");
                }

                if (!string.Equals(capturedCurrency, "USD", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Unexpected currency {Currency} for token {Token}", capturedCurrency, token);
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Tiền tệ không hợp lệ.";
                    return RedirectToAction("Deposit");
                }

                var tolerance = 0.02m;
                if (Math.Abs(capturedUsd - order.AmountUSD) > tolerance)
                {
                    _logger.LogWarning("Captured USD {Captured} does not match expected USD {Expected} for deposit localOrder {LocalOrderId}", capturedUsd, order.AmountUSD, order.Id);
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Số tiền thanh toán không khớp.";
                    return RedirectToAction("Deposit");
                }

                using var trx = await _context.Database.BeginTransactionAsync();
                try
                {
                    order.Status = "Completed";
                    order.CompletedAtUtc = DateTime.UtcNow;
                    order.PayPalCaptureId = capture.Id;
                    order.PayPalOrderId = token;

                    var user = await _context.UserAccounts.FindAsync(order.UserId);
                    if (user == null)
                    {
                        order.Status = "Failed";
                        await _context.SaveChangesAsync();
                        TempData["ErrorMessage"] = "User không tồn tại, nạp tiền thất bại!";
                        return RedirectToAction("Deposit");
                    }

                    user.Wallet += order.AmountVND;

                    var depositRecord = new Deposit
                    {
                        UserId = user.UserId,
                        Amount = order.AmountVND,
                        CreatedAt = DateTime.UtcNow,
                        PayPalTransactionId = token
                    };

                    _context.Deposits.Add(depositRecord);
                    await _context.SaveChangesAsync();
                    await trx.CommitAsync();

                    TempData["SuccessMessage"] = $"Bạn đã nạp {order.AmountVND:N0} VNĐ vào ví thành công!";
                    return RedirectToAction("Deposit");
                }
                catch (Exception ex)
                {
                    await trx.RollbackAsync();
                    _logger.LogError(ex, "Error finalizing deposit for localOrder {LocalOrderId}", order.Id);
                    order.Status = "Failed";
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi khi xử lý giao dịch. Vui lòng liên hệ quản trị.";
                    return RedirectToAction("Deposit");
                }
            }
            catch (HttpException httpEx)
            {
                _logger.LogError(httpEx, "PayPal capture failed for deposit token {Token}", token);
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                TempData["ErrorMessage"] = "Thanh toán thất bại khi xác nhận với PayPal.";
                return RedirectToAction("Deposit");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error processing DepositSuccess token {Token}", token);
                order.Status = "Failed";
                await _context.SaveChangesAsync();
                TempData["ErrorMessage"] = "Có lỗi nội bộ.";
                return RedirectToAction("Deposit");
            }
        }
        #endregion

        [AllowAnonymous]
        public async Task<IActionResult> Cancel(int localOrderId)
        {
            var order = await _context.PaymentOrders.FindAsync(localOrderId);
            if (order != null && order.Status == "Pending")
            {
                order.Status = "Cancelled";
                await _context.SaveChangesAsync();
            }

            TempData["ErrorMessage"] = "Thanh toán đã bị hủy.";
            // Nếu là deposit redirect về Deposit, nếu donate redirect về project details (nếu có)
            if (order?.Purpose == "Deposit") return RedirectToAction("Deposit");
            return RedirectToAction("Details", "Project", new { area = "Project", id = order?.ProjectId });
        }

        private string GetPayPalBaseUrl()
        {
            var mode = (_config["PayPal:Mode"] ?? "sandbox").ToLower();
            return mode == "sandbox" ? "https://api-m.sandbox.paypal.com" : "https://api-m.paypal.com";
        }

        // GET: show withdraw form (owner only)
        [HttpGet]
        public async Task<IActionResult> Withdraw(int projectId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập.";
                return RedirectToAction("Index", "Home");
            }
            int userId = int.Parse(userIdClaim);

            var project = await _context.Projects.FindAsync(projectId);
            if (project == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy dự án.";
                return RedirectToAction("Index", "Home");
            }

            // chỉ owner của project mới rút
            if (project.UserId != userId)
            {
                TempData["ErrorMessage"] = "Bạn không có quyền rút tiền từ dự án này.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            // tính số tiền đã rút (Pending/Processing/Completed) — loại trừ Failed
            var totalPayouts = await _context.Payouts
                .Where(p => p.ProjectId == projectId)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            var available = project.TotalDonated - totalPayouts;
            if (available < 0) available = 0m;

            ViewBag.Available = available;
            ViewBag.Project = project;
            return View(); // bạn cần tạo view Withdraw.cshtml (form amount + receiver email)
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int projectId, decimal amount, string receiverEmail)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["ErrorMessage"] = "Bạn cần đăng nhập.";
                return RedirectToAction("Index", "Home");
            }
            int userId = int.Parse(userIdClaim);

            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền không hợp lệ.";
                return RedirectToAction("Withdraw", new { projectId });
            }

            if (string.IsNullOrEmpty(receiverEmail))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập email PayPal nhận tiền.";
                return RedirectToAction("Withdraw", new { projectId });
            }

            var project = await _context.Projects.FindAsync(projectId);
            if (project == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy dự án.";
                return RedirectToAction("Index", "Home");
            }

            if (project.UserId != userId)
            {
                TempData["ErrorMessage"] = "Bạn không có quyền rút tiền từ dự án này.";
                return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
            }

            // tính số tiền đã rút (Pending/Processing/Completed) — loại trừ Failed
            var totalPayouts = await _context.Payouts
                .Where(p => p.ProjectId == projectId)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            var available = project.TotalDonated - totalPayouts;
            if (available < 0) available = 0m;

            if (amount > available)
            {
                TempData["ErrorMessage"] = $"Số tiền rút vượt quá số tiền khả dụng ({available:N2}).";
                return RedirectToAction("Withdraw", new { projectId });
            }

            // Tạo record payout (Pending) trước
            var payout = new Donation.Data.Models.Payout
            {
                UserId = userId,
                ProjectId = projectId,
                Amount = amount,
                ReceiverEmail = receiverEmail,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Payouts.Add(payout);
            await _context.SaveChangesAsync(); // để có PayoutId dùng sender_item_id

            // Gọi PayPal Payout API trong try/catch
            try
            {
                var (success, payPalPayoutId, raw, isCompleted, error) = await SendPayoutToPayPalAsync(payout.PayoutId, receiverEmail, amount/24000, "USD");

                payout.PayPalPayoutId = payPalPayoutId;
                if (!success)
                {
                    _logger.LogWarning("Payout {PayoutId} failed init: {Error}", payout.PayoutId, error);
                    await _context.SaveChangesAsync();
                    TempData["ErrorMessage"] = "Không thể gửi yêu cầu rút tiền tới PayPal. Vui lòng thử lại sau.";
                    return RedirectToAction("Withdraw", new { projectId });
                }

                // Nếu PayPal trả trạng thái hoàn tất ngay
                if (isCompleted)
                {
                    using var trx = await _context.Database.BeginTransactionAsync();
                    try
                    {
                        await _context.SaveChangesAsync();

                        // cập nhật project.TotalDonated? (nên trừ tiền đã rút khỏi available tracking done via payouts summary)
                        // ở model của bạn project.TotalDonated giữ tổng quyên góp; ta không giảm nó nhưng tính available bằng cách trừ payouts
                        await trx.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        await trx.RollbackAsync();
                        _logger.LogError(ex, "Error finalizing payout {PayoutId}", payout.PayoutId);
                        await _context.SaveChangesAsync();
                        TempData["ErrorMessage"] = "Đã xảy ra lỗi khi cập nhật giao dịch.";
                        return RedirectToAction("Withdraw", new { projectId });
                    }

                    TempData["SuccessMessage"] = "Rút tiền thành công (đã chuyển).";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
                }
                else
                {
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Yêu cầu rút tiền đã được gửi. Vui lòng chờ xử lý.";
                    return RedirectToAction("Details", "Project", new { area = "Project", id = projectId });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending payout {PayoutId}", payout.PayoutId);
                await _context.SaveChangesAsync();

                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi thực hiện rút tiền. Vui lòng thử lại hoặc liên hệ quản trị.";
                return RedirectToAction("Withdraw", new { projectId });
            }
        }

        private async Task<string> GetPayPalAccessTokenAsync()
        {
            var clientId = _config["PayPal:ClientId"];
            var secret = _config["PayPal:Secret"];
            var baseUrl = GetPayPalBaseUrl();

            using var http = new NetHttp.HttpClient { BaseAddress = new Uri(baseUrl) };
            var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{secret}"));
            http.DefaultRequestHeaders.Authorization = new NetHeaders.AuthenticationHeaderValue("Basic", auth);

            var content = new NetHttp.FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("grant_type", "client_credentials") });
            var res = await http.PostAsync("/v1/oauth2/token", content);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
            {
                _logger.LogError("GetPayPalAccessTokenAsync failed: {Status} {Body}", res.StatusCode, body);
                throw new Exception("Không lấy được token PayPal.");
            }

            using var doc = NetJson.JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("access_token", out var tok))
                return tok.GetString() ?? throw new Exception("No access token");
            throw new Exception("No access token in PayPal response.");
        }

        /// <summary>
        /// Gửi 1 payout item (single) tới PayPal Payouts API.
        /// </summary>
        /// <returns>tuple(success, batchId or itemId, rawResponse, isCompleted)</returns>
        private async Task<(bool Success, string? PayPalPayoutId, string RawResponse, bool IsCompleted, string? Error)> SendPayoutToPayPalAsync(int localPayoutId, string receiverEmail, decimal amount, string currency = "USD")
        {
            var baseUrl = GetPayPalBaseUrl();
            var token = await GetPayPalAccessTokenAsync();

            var payload = new
            {
                sender_batch_header = new
                {
                    sender_batch_id = $"payout_{Guid.NewGuid()}",
                    email_subject = "Bạn vừa nhận được khoản rút tiền"
                },
                items = new[]
                {
                    new
                    {
                        recipient_type = "EMAIL",
                        amount = new { value = amount.ToString("F2", CultureInfo.InvariantCulture), currency = currency },
                        receiver = receiverEmail,
                        note = "Rút tiền từ dự án",
                        sender_item_id = localPayoutId.ToString()
                    }
                }
            };

            using var http = new NetHttp.HttpClient { BaseAddress = new Uri(baseUrl) };
            http.DefaultRequestHeaders.Authorization = new NetHeaders.AuthenticationHeaderValue("Bearer", token);
            http.DefaultRequestHeaders.Accept.Add(new NetHeaders.MediaTypeWithQualityHeaderValue("application/json"));

            var json = NetJson.JsonSerializer.Serialize(payload);
            var res = await http.PostAsync("/v1/payments/payouts", new NetHttp.StringContent(json, Encoding.UTF8, "application/json"));
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
            {
                _logger.LogError("PayPal Payouts failed. Status: {Status}. Body: {Body}", res.StatusCode, body);
                return (false, null, body, false, $"HTTP {res.StatusCode}");
            }

            // parse response: có thể chứa batch_header.batch_id và items[0].payout_item_id (hoặc item_id)
            try
            {
                using var doc = NetJson.JsonDocument.Parse(body);
                var root = doc.RootElement;
                string? batchId = null;
                string? itemId = null;
                bool completed = false;

                if (root.TryGetProperty("batch_header", out var bh) && bh.TryGetProperty("payout_batch_id", out var pbid))
                    batchId = pbid.GetString();

                if (root.TryGetProperty("items", out var items) && items.GetArrayLength() > 0)
                {
                    var it = items[0];
                    if (it.TryGetProperty("payout_item_id", out var piid)) itemId = piid.GetString();
                    if (it.TryGetProperty("transaction_status", out var tx))
                    {
                        var statusStr = tx.GetString();
                        // transaction_status may be "SUCCESS"/"PENDING" etc.
                        completed = string.Equals(statusStr, "SUCCESS", StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(statusStr, "COMPLETED", StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(statusStr, "SUCCESSFUL", StringComparison.OrdinalIgnoreCase);
                    }
                }

                return (true, batchId ?? itemId, body, completed, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing PayPal payout response: {Body}", body);
                return (true, null, body, false, null);
            }
        }

    }
}
