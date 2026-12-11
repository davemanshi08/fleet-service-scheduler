using FleetScheduler.Web.Models;
using FleetScheduler.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FleetScheduler.Web.Controllers;

/// <summary>Server-rendered MVC screens for the front desk.</summary>
public sealed class BookingsController(IBookingService bookings, TimeProvider clock) : Controller
{
    [HttpGet("/")]
    [HttpGet("/bookings/{day?}")]
    public async Task<IActionResult> Index(DateOnly? day, CancellationToken ct)
    {
        var d = day ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var form = new BookingForm { StartUtc = d.ToDateTime(new TimeOnly(9, 0)) };
        return View(new DayViewModel(d, await bookings.ForDayAsync(d, ct), form));
    }

    [HttpPost("/bookings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] BookingForm form, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(form.StartUtc);
        if (ModelState.IsValid)
        {
            var result = await bookings.BookAsync(
                new BookingRequest(form.Registration, form.CustomerEmail, form.Service, form.HeavyVehicle, form.StartUtc), ct);
            if (result is BookingResult.Booked booked)
            {
                TempData["Message"] = $"Booked {booked.Booking.Registration} into {booked.Booking.Bay?.Name}.";
                return RedirectToAction(nameof(Index), new { day = day.ToString("yyyy-MM-dd") });
            }
            ModelState.AddModelError(string.Empty, ((BookingResult.Rejected)result).Reason);
        }
        return View(nameof(Index), new DayViewModel(day, await bookings.ForDayAsync(day, ct), form));
    }

    [HttpPost("/bookings/{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, DateOnly day, CancellationToken ct)
    {
        await bookings.CancelAsync(id, ct);
        return RedirectToAction(nameof(Index), new { day = day.ToString("yyyy-MM-dd") });
    }
}
