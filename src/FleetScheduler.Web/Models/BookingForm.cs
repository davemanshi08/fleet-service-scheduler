using System.ComponentModel.DataAnnotations;
using FleetScheduler.Web.Domain;

namespace FleetScheduler.Web.Models;

public sealed class BookingForm
{
    [Required, StringLength(15, MinimumLength = 4), Display(Name = "Registration")]
    public string Registration { get; set; } = "";

    [Required, EmailAddress, Display(Name = "Customer email")]
    public string CustomerEmail { get; set; } = "";

    [Required]
    public ServiceType Service { get; set; } = ServiceType.Inspection;

    [Display(Name = "Heavy vehicle")]
    public bool HeavyVehicle { get; set; }

    [Required, DataType(DataType.DateTime), Display(Name = "Start (UTC)")]
    public DateTime StartUtc { get; set; }
}

public sealed record DayViewModel(DateOnly Day, IReadOnlyList<Booking> Bookings, BookingForm Form);
