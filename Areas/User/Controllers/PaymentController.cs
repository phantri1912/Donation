using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using CharityDonation.Data;
using CharityDonation.Data.Models;
using PayPalCheckoutSdk.Core;
using PayPalCheckoutSdk.Orders;
using PayPalHttp;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace CharityDonation.Areas.User.Controllers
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
            if (project == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy dự án.";
                return RedirectToAction("Index", "Home");
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int? userId = string.IsNullOrEmpty(userIdClaim) ? (int?)null : int.Parse(userIdClaim);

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
    }
}
