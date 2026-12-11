using FleetScheduler.Web.Domain;
using FleetScheduler.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FleetScheduler.Web.Controllers.Api;

/// <summary>JSON API used by the PWA's offline refresh and by other systems (e.g. a DMS).</summary>
[ApiController]
[Route("api/bookings")]
public sealed class BookingsApiController(IBookingService bookings) : ControllerBase
{
    public sealed record BookingDto(int Id, string Bay, string Registration, string Service, DateTime StartUtc, DateTime EndUtc);

    private static BookingDto ToDto(Booking b) =>
        new(b.Id, b.Bay?.Name ?? $"Bay {b.BayId}", b.Registration, b.Service.ToString(), b.StartUtc, b.EndUtc);

    [HttpGet("{day}")]
    public async Task<IEnumerable<BookingDto>> ForDay(DateOnly day, CancellationToken ct)
        => (await bookings.ForDayAsync(day, ct)).Select(ToDto);

    [HttpPost]
    [ProducesResponseType<BookingDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Book(BookingRequest request, CancellationToken ct) =>
        await bookings.BookAsync(request, ct) switch
        {
            BookingResult.Booked b => Created($"/api/bookings/{DateOnly.FromDateTime(b.Booking.StartUtc):yyyy-MM-dd}", ToDto(b.Booking)),
            BookingResult.Rejected r => Problem(r.Reason, statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException(),
        };

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        => await bookings.CancelAsync(id, ct) ? NoContent() : NotFound();
}
