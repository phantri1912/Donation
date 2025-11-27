using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Donation.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Donation.Services;

public class ProjectExpiryService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProjectExpiryService> _logger;

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private const int ExpiredStatusId = 7;

    public ProjectExpiryService(IServiceProvider serviceProvider, ILogger<ProjectExpiryService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ProjectExpiryService started");

        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndMarkExpiredProjectsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // graceful shutdown
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while marking expired projects");
            }

            try
            {
                var next = await timer.WaitForNextTickAsync(stoppingToken);
                if (!next) break;
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("ProjectExpiryService stopped");
    }

    private async Task CheckAndMarkExpiredProjectsAsync(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GrabTuThienContext>();

        var now = DateTime.Now; // adjust to UtcNow if your EndTime is stored in UTC

        var expired = await db.Projects
            .Where(p => p.EndTime != null && p.EndTime < now && p.ProjectStatusId != ExpiredStatusId)
            .ToListAsync(ct);

        if (expired.Count == 0)
        {
            return;
        }

        foreach (var p in expired)
        {
            p.ProjectStatusId = ExpiredStatusId;
        }

        var updated = await db.SaveChangesAsync(ct);
        _logger.LogInformation("Marked {Count} project(s) as expired (status {StatusId})", updated, ExpiredStatusId);
    }
}
