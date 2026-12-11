using FleetScheduler.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace FleetScheduler.Web.Data;

public class SchedulerDbContext(DbContextOptions<SchedulerDbContext> options) : DbContext(options)
{
    public DbSet<ServiceBay> Bays => Set<ServiceBay>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ServiceBay>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(50);
            e.HasData(
                new ServiceBay { Id = 1, Name = "Bay 1" },
                new ServiceBay { Id = 2, Name = "Bay 2" },
                new ServiceBay { Id = 3, Name = "Heavy Bay", SupportsHeavyVehicles = true });
        });
        b.Entity<Booking>(e =>
        {
            e.Property(x => x.Registration).HasMaxLength(15);
            e.Property(x => x.CustomerEmail).HasMaxLength(254);
            e.Property(x => x.Service).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.BayId, x.StartUtc });
            e.HasIndex(x => new { x.ReminderSent, x.StartUtc });
        });
    }
}
