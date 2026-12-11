using FleetScheduler.Web.Data;
using FleetScheduler.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace FleetScheduler.Web.Services;

public sealed record BookingRequest(string Registration, string CustomerEmail, ServiceType Service, bool HeavyVehicle, DateTime StartUtc);

public abstract record BookingResult
{
    public sealed record Booked(Booking Booking) : BookingResult;
    public sealed record Rejected(string Reason) : BookingResult;
}

public interface IBookingService
{
    Task<IReadOnlyList<Booking>> ForDayAsync(DateOnly day, CancellationToken ct);
    Task<BookingResult> BookAsync(BookingRequest request, CancellationToken ct);
    Task<bool> CancelAsync(int id, CancellationToken ct);
}

/// <summary>
/// Books a vehicle into the first free bay that can take it. Business hours and
/// lead time are enforced here so the MVC form and the JSON API share one set of rules.
/// </summary>
public sealed class BookingService(SchedulerDbContext db, TimeProvider clock) : IBookingService
{
    public static readonly TimeOnly Opens = new(8, 0);
    public static readonly TimeOnly Closes = new(18, 0);

    public async Task<IReadOnlyList<Booking>> ForDayAsync(DateOnly day, CancellationToken ct)
    {
        var from = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var to = from.AddDays(1);
        return await db.Bookings.AsNoTracking().Include(b => b.Bay)
            .Where(b => b.StartUtc >= from && b.StartUtc < to)
            .OrderBy(b => b.StartUtc).ThenBy(b => b.BayId)
            .ToListAsync(ct);
    }

    public async Task<BookingResult> BookAsync(BookingRequest r, CancellationToken ct)
    {
        var start = DateTime.SpecifyKind(r.StartUtc, DateTimeKind.Utc);
        var end = start + ServiceDurations.For(r.Service);

        if (start < clock.GetUtcNow().UtcDateTime.AddHours(1))
            return new BookingResult.Rejected("Bookings need at least one hour's notice.");
        if (TimeOnly.FromDateTime(start) < Opens || TimeOnly.FromDateTime(end) > Closes || end.Date != start.Date)
            return new BookingResult.Rejected($"The workshop is open {Opens:HH\\:mm}–{Closes:HH\\:mm}.");

        var bays = await db.Bays.Where(b => !r.HeavyVehicle || b.SupportsHeavyVehicles).OrderBy(b => b.Id).ToListAsync(ct);
        var clashes = await db.Bookings
            .Where(b => b.StartUtc < end && start < b.EndUtc)
            .Select(b => b.BayId).Distinct().ToListAsync(ct);
        var bay = bays.FirstOrDefault(b => !clashes.Contains(b.Id));
        if (bay is null)
            return new BookingResult.Rejected("No suitable bay is free at that time.");

        var booking = new Booking
        {
            BayId = bay.Id,
            Registration = r.Registration.Replace(" ", "").ToUpperInvariant(),
            CustomerEmail = r.CustomerEmail.Trim(),
            Service = r.Service,
            HeavyVehicle = r.HeavyVehicle,
            StartUtc = start,
            EndUtc = end,
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);
        booking.Bay = bay;
        return new BookingResult.Booked(booking);
    }

    public async Task<bool> CancelAsync(int id, CancellationToken ct)
    {
        var booking = await db.Bookings.FindAsync([id], ct);
        if (booking is null) return false;
        db.Bookings.Remove(booking);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
