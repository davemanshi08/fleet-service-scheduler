using FleetScheduler.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FleetScheduler.Web.Services;

public interface INotifier
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct);
}

/// <summary>Writes to the log; swap for SMTP/Teams/SendGrid in a real deployment.</summary>
public sealed class LogNotifier(ILogger<LogNotifier> log) : INotifier
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        log.LogInformation("Reminder to {To}: {Subject}", to, subject);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Background job (the hosted-service equivalent of a Windows Service) that sends a
/// reminder for every booking starting in the next 24 hours, once.
/// </summary>
public sealed class ReminderWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ReminderWorker> log) : BackgroundService
{
    internal static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        do
        {
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Reminder run failed"); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task<int> RunOnceAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SchedulerDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<INotifier>();
        var now = clock.GetUtcNow().UtcDateTime;

        var due = await db.Bookings
            .Where(b => !b.ReminderSent && b.StartUtc > now && b.StartUtc <= now.AddHours(24))
            .ToListAsync(ct);
        foreach (var b in due)
        {
            await notifier.SendAsync(b.CustomerEmail, $"Service booking for {b.Registration}",
                $"Your {b.Service} is booked for {b.StartUtc:dd MMM HH:mm} UTC.", ct);
            b.ReminderSent = true;
        }
        await db.SaveChangesAsync(ct);
        return due.Count;
    }
}
