using FleetScheduler.Web.Data;
using FleetScheduler.Web.Domain;
using FleetScheduler.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace FleetScheduler.Tests;

public class BookingServiceTests
{
    // "Now" is 07:00 UTC on 1 Dec; the workshop opens at 08:00.
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
    private static DateTime At(int h, int m = 0) => new(2026, 12, 1, h, m, 0, DateTimeKind.Utc);

    internal static SchedulerDbContext NewDb()
    {
        var db = new SchedulerDbContext(new DbContextOptionsBuilder<SchedulerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Database.EnsureCreated();
        return db;
    }

    private static BookingService NewService(SchedulerDbContext db) => new(db, new FakeTimeProvider(Now));

    private static BookingRequest Req(DateTime start, ServiceType s = ServiceType.Brakes, bool heavy = false)
        => new("ka 01 ab 1234", "fleet@example.com", s, heavy, start);

    [Fact]
    public async Task Books_first_free_bay_and_normalises_registration()
    {
        var svc = NewService(NewDb());
        var result = Assert.IsType<BookingResult.Booked>(await svc.BookAsync(Req(At(9)), default));
        Assert.Equal(1, result.Booking.BayId);
        Assert.Equal("KA01AB1234", result.Booking.Registration);
        Assert.Equal(At(10, 30), result.Booking.EndUtc); // brakes = 90 min
    }

    [Fact]
    public async Task Overlapping_bookings_go_to_the_next_bay_then_get_rejected()
    {
        var svc = NewService(NewDb());
        Assert.Equal(1, Assert.IsType<BookingResult.Booked>(await svc.BookAsync(Req(At(9)), default)).Booking.BayId);
        Assert.Equal(2, Assert.IsType<BookingResult.Booked>(await svc.BookAsync(Req(At(10)), default)).Booking.BayId);
        Assert.Equal(3, Assert.IsType<BookingResult.Booked>(await svc.BookAsync(Req(At(10)), default)).Booking.BayId);
        Assert.IsType<BookingResult.Rejected>(await svc.BookAsync(Req(At(10)), default));
    }

    [Fact]
    public async Task Back_to_back_bookings_do_not_clash()
    {
        var svc = NewService(NewDb());
        await svc.BookAsync(Req(At(9)), default);                               // 09:00–10:30
        var next = await svc.BookAsync(Req(At(10, 30)), default);               // starts as previous ends
        Assert.Equal(1, Assert.IsType<BookingResult.Booked>(next).Booking.BayId);
    }

    [Fact]
    public async Task Heavy_vehicles_only_use_heavy_bays()
    {
        var svc = NewService(NewDb());
        var booked = Assert.IsType<BookingResult.Booked>(await svc.BookAsync(Req(At(9), heavy: true), default));
        Assert.Equal(3, booked.Booking.BayId);
        Assert.IsType<BookingResult.Rejected>(await svc.BookAsync(Req(At(9, 30), heavy: true), default));
    }

    [Theory]
    [InlineData(7, 30)]   // under one hour's notice
    [InlineData(17, 0)]   // 90-minute job would finish after 18:00
    [InlineData(6, 0)]    // before opening (and in the past)
    public async Task Rejects_bookings_outside_the_rules(int hour, int minute)
    {
        var svc = NewService(NewDb());
        Assert.IsType<BookingResult.Rejected>(await svc.BookAsync(Req(At(hour, minute)), default));
    }

    [Fact]
    public async Task Cancel_removes_booking()
    {
        var db = NewDb();
        var svc = NewService(db);
        var booked = Assert.IsType<BookingResult.Booked>(await svc.BookAsync(Req(At(9)), default));
        Assert.True(await svc.CancelAsync(booked.Booking.Id, default));
        Assert.False(await svc.CancelAsync(booked.Booking.Id, default));
        Assert.Empty(await svc.ForDayAsync(DateOnly.FromDateTime(At(0)), default));
    }
}
