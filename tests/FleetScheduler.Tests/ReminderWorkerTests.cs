using FleetScheduler.Web.Data;
using FleetScheduler.Web.Domain;
using FleetScheduler.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FleetScheduler.Tests;

public class ReminderWorkerTests
{
    private sealed class CapturingNotifier : INotifier
    {
        public List<string> Sent { get; } = [];
        public Task SendAsync(string to, string subject, string body, CancellationToken ct)
        {
            Sent.Add(subject);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Sends_each_reminder_once_for_bookings_in_the_next_day()
    {
        var now = new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
        var db = BookingServiceTests.NewDb();
        Booking Make(string reg, DateTime start) => new()
        {
            BayId = 1, Registration = reg, CustomerEmail = "x@example.com", Service = ServiceType.Inspection,
            StartUtc = start, EndUtc = start.AddMinutes(30),
        };
        db.Bookings.AddRange(
            Make("SOON", now.UtcDateTime.AddHours(3)),
            Make("LATER", now.UtcDateTime.AddDays(3)),
            Make("PAST", now.UtcDateTime.AddHours(-2)));
        await db.SaveChangesAsync();

        var notifier = new CapturingNotifier();
        var services = new ServiceCollection()
            .AddSingleton(db)
            .AddSingleton<INotifier>(notifier)
            .BuildServiceProvider();
        var worker = new ReminderWorker(services.GetRequiredService<IServiceScopeFactory>(),
            new FakeTimeProvider(now), NullLogger<ReminderWorker>.Instance);

        Assert.Equal(1, await worker.RunOnceAsync(default));
        Assert.Equal(0, await worker.RunOnceAsync(default));
        Assert.Single(notifier.Sent);
        Assert.Contains("SOON", notifier.Sent[0]);
    }
}
