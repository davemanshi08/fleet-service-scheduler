using System.Text.Json.Serialization;
using FleetScheduler.Web.Data;
using FleetScheduler.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<SchedulerDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Scheduler")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<INotifier, LogNotifier>();
builder.Services.AddHostedService<ReminderWorker>();

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/error");
else { app.UseSwagger(); app.UseSwaggerUI(); }

app.UseStaticFiles();
app.UseRouting();
app.MapControllers();

using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<SchedulerDbContext>().Database.EnsureCreatedAsync();

app.Run();

public partial class Program;
