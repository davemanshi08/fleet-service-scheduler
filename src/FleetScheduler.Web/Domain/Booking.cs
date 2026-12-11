namespace FleetScheduler.Web.Domain;

public class ServiceBay
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public bool SupportsHeavyVehicles { get; set; }
}

public enum ServiceType { Inspection, OilChange, Brakes, Tyres, Diagnostics }

public class Booking
{
    public int Id { get; set; }
    public int BayId { get; set; }
    public ServiceBay? Bay { get; set; }
    public required string Registration { get; set; }
    public required string CustomerEmail { get; set; }
    public ServiceType Service { get; set; }
    public bool HeavyVehicle { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public bool ReminderSent { get; set; }

    public bool Overlaps(DateTime startUtc, DateTime endUtc) => StartUtc < endUtc && startUtc < EndUtc;
}

public static class ServiceDurations
{
    public static TimeSpan For(ServiceType type) => type switch
    {
        ServiceType.Inspection => TimeSpan.FromMinutes(30),
        ServiceType.OilChange => TimeSpan.FromMinutes(45),
        ServiceType.Tyres => TimeSpan.FromMinutes(60),
        ServiceType.Brakes => TimeSpan.FromMinutes(90),
        ServiceType.Diagnostics => TimeSpan.FromMinutes(120),
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
