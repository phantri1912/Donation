using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Donation.Data;
using Donation.ViewModels;
using Donation.Data.Models;

namespace Donation.Services
{
    public interface IDonateHistoryBLL
    {
        Task<List<DonateHistoryVM>> GetAllDonationsAsync();
        Task<List<DonateHistoryVM>> GetAllDonationMoneysAsync();
        Task<decimal> GetTotalDonationsAsync();
        Task<AdminDashboardVM> GetDashboardAsync();
    }
    public class DonateHistoryBLL : IDonateHistoryBLL
    {
        private readonly GrabTuThienContext _context;

        public DonateHistoryBLL(GrabTuThienContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Trả về danh sách donate mapped từ table Donations (nếu có).
        /// </summary>
        public async Task<List<DonateHistoryVM>> GetAllDonationsAsync()
        {
            // Nếu DbSet Donations tồn tại, dùng nó
            try
            {
                if (_context.GetType().GetProperty("Donations") != null)
                {
                    var list = await _context.Donations
                        .AsNoTracking()
                        .Include(d => d.User)
                        .Include(d => d.Guest)
                        .Include(d => d.Project)
                        .ToListAsync();

                    var mapped = list.Select(x => new DonateHistoryVM
                    {
                        DonateId = x.DonationId,
                        PayPalTransactionId = null,
                        ProjectId = x.ProjectId,
                        Project = x.Project,
                        ProjectName = x.Project?.ProjectName,
                        UserId = x.UserId,
                        User = x.User,
                        GuestId = x.GuestId,
                        Guest = x.Guest,
                        UserFullName = x.User?.FullName ?? x.Guest?.FullName ?? "Unknown",
                        UserEmail = x.User?.Email ?? x.Guest?.Email,
                        Amount = x.Amount,
                        DonateDate = x.CreatedAt
                    })
                    .OrderByDescending(x => x.DonateDate)
                    .ToList();

                    return mapped;
                }
            }
            catch
            {
                // nếu lỗi, fallback tiếp
            }

            return new List<DonateHistoryVM>();
        }


        /// <summary>
        /// Trả về danh sách donate mapped từ table DonationMoneys (nếu có).
        /// </summary>
        public async Task<List<DonateHistoryVM>> GetAllDonationMoneysAsync()
        {
            try
            {
                // Nếu entity DonationMoney được định nghĩa trong model, Set<DonationMoney>() sẽ hoạt động
                var list = await _context.Set<DonationMoney>()
                    .AsNoTracking()
                    .Include(dm => dm.Project)
                    .Include(dm => dm.User)
                    .ToListAsync();

                var mapped = list.Select(x => new DonateHistoryVM
                {
                    DonateId = x.DonationId,
                    PayPalTransactionId = x.PayPalTransactionId,
                    ProjectId = x.ProjectId,
                    Project = x.Project,
                    ProjectName = x.Project?.ProjectName,
                    UserId = x.UserId,
                    User = x.User,
                    GuestId = null,
                    Guest = null,
                    UserFullName = x.User?.FullName ?? x.User?.Email ?? "Unknown",
                    UserEmail = x.User?.Email,
                    Amount = x.Amount,
                    DonateDate = x.CreatedAt
                })
                .OrderByDescending(x => x.DonateDate)
                .ToList();

                return mapped;
            }
            catch
            {
                // Nếu entity không tồn tại hoặc lỗi, trả rỗng
                return new List<DonateHistoryVM>();
            }
        }

        /// <summary>
        /// Tổng tiền (ưu tiên DonationMoneys, fallback Donations)
        /// </summary>
        public async Task<decimal> GetTotalDonationsAsync()
        {
            try
            {
                // Try DonationMoneys first
                if (_context.Model.FindEntityType(typeof(DonationMoney)) != null)
                {
                    return await _context.Set<DonationMoney>().AsNoTracking().SumAsync(dm => dm.Amount);
                }
            }
            catch { /* ignore */ }

            try
            {
                if (_context.GetType().GetProperty("Donations") != null)
                {
                    return await _context.Donations.AsNoTracking().SumAsync(d => d.Amount);
                }
            }
            catch { /* ignore */ }

            return 0m;
        }
        public async Task<decimal> GetTotalDonationsByProjectIdAsync()
        {
            try
            {
                // Try DonationMoneys first
                if (_context.Model.FindEntityType(typeof(DonationMoney)) != null)
                {
                    return await _context.Set<DonationMoney>().AsNoTracking().SumAsync(dm => dm.Amount);
                }
            }
            catch { /* ignore */ }

            try
            {
                if (_context.GetType().GetProperty("Donations") != null)
                {
                    return await _context.Donations.AsNoTracking().SumAsync(d => d.Amount);
                }
            }
            catch { /* ignore */ }

            return 0m;
        }

        

        /// <summary>
        /// Trả AdminDashboardVM: danh sách donate (mapped), tổng tiền, tổng dự án và dữ liệu chart theo tháng:
        /// ChartLabels (yyyy-MM), ChartDataAmounts (decimal), ChartDataProjectCounts (int)
        /// </summary>
        public async Task<AdminDashboardVM> GetDashboardAsync()
        {
            var vm = new AdminDashboardVM();

            // 1) Lấy mapped donate (ưu tiên DonationMoneys nếu có)
            List<DonateHistoryVM> mapped = new List<DonateHistoryVM>();

            // Prefer DonationMoneys if entity present
            if (_context.Model.FindEntityType(typeof(DonationMoney)) != null)
            {
                var dmList = await _context.Set<DonationMoney>()
                    .AsNoTracking()
                    .Include(dm => dm.Project)
                    .Include(dm => dm.User)
                    .ToListAsync();

                mapped = dmList.Select(x => new DonateHistoryVM
                {
                    DonateId = x.DonationId,
                    PayPalTransactionId = x.PayPalTransactionId,
                    ProjectId = x.ProjectId,
                    Project = x.Project,
                    ProjectName = x.Project?.ProjectName,
                    UserId = x.UserId,
                    User = x.User,
                    GuestId = null,
                    Guest = null,
                    UserFullName = x.User?.FullName ?? x.User?.Email ?? "Unknown",
                    UserEmail = x.User?.Email,
                    Amount = x.Amount,
                    DonateDate = x.CreatedAt
                })
                .OrderByDescending(x => x.DonateDate)
                .ToList();

                vm.TotalAmount = mapped.Sum(x => x.Amount);
            }
            else if (_context.GetType().GetProperty("Donations") != null)
            {
                // fallback to Donations table
                var list = await _context.Donations
                    .AsNoTracking()
                    .Include(d => d.Project)
                    .Include(d => d.User)
                    .Include(d => d.Guest)
                    .ToListAsync();

                mapped = list.Select(x => new DonateHistoryVM
                {
                    DonateId = x.DonationId,
                    PayPalTransactionId = null,
                    ProjectId = x.ProjectId,
                    Project = x.Project,
                    ProjectName = x.Project?.ProjectName,
                    UserId = x.UserId,
                    User = x.User,
                    GuestId = x.GuestId,
                    Guest = x.Guest,
                    UserFullName = x.User?.FullName ?? x.Guest?.FullName ?? "Unknown",
                    UserEmail = x.User?.Email ?? x.Guest?.Email,
                    Amount = x.Amount,
                    DonateDate = x.CreatedAt
                })
                .OrderByDescending(x => x.DonateDate)
                .ToList();

                vm.TotalAmount = mapped.Sum(x => x.Amount);
            }

            vm.Donations = mapped;
            vm.TotalProjects = mapped.Select(x => x.ProjectId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().Count();

            // If no data or no dates, return (chart empty)
            if (!mapped.Any() || !mapped.Any(x => x.DonateDate.HasValue))
                return vm;

            // 2) Group by month and fill labels + two datasets (amounts and project counts)
            var minDate = mapped.Where(x => x.DonateDate.HasValue).Min(x => x.DonateDate!.Value);
            var maxDate = mapped.Where(x => x.DonateDate.HasValue).Max(x => x.DonateDate!.Value);

            var start = new DateTime(minDate.Year, minDate.Month, 1);
            var end = new DateTime(maxDate.Year, maxDate.Month, 1);

            var months = new List<DateTime>();
            var cursor = start;
            while (cursor <= end)
            {
                months.Add(cursor);
                cursor = cursor.AddMonths(1);
            }

            // Grouped dictionary: key = first-of-month DateTime, value = (totalAmount, projectCount)
            var grouped = mapped
                .Where(x => x.DonateDate.HasValue)
                .GroupBy(x => new DateTime(x.DonateDate!.Value.Year, x.DonateDate!.Value.Month, 1))
                .ToDictionary(
                    g => g.Key,
                    g => new
                    {
                        TotalAmount = g.Sum(x => x.Amount),
                        ProjectCount = g.Select(x => x.ProjectId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().Count()
                    }
                );

            foreach (var m in months)
            {
                vm.ChartLabels.Add(m.ToString("yyyy-MM"));

                if (grouped.TryGetValue(m, out var val))
                {
                    vm.ChartDataAmounts.Add(val.TotalAmount);
                    vm.ChartDataProjectCounts.Add(val.ProjectCount);
                }
                else
                {
                    vm.ChartDataAmounts.Add(0m);
                    vm.ChartDataProjectCounts.Add(0);
                }
            }

            return vm;
        }
    }
}
