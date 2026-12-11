# Fleet Service Scheduler

Workshop bay booking for fleet vehicles: **ASP.NET Core 8 MVC + Web API + SQL Server**, installable as a **PWA**.

The front desk books a vehicle into a service bay; the app picks the first free bay that can take the vehicle, enforces opening hours and notice period, and a background worker emails reminders the day before.

## What it shows

| Area | Where |
|---|---|
| ASP.NET Core MVC (Razor views, tag helpers, model validation, anti-forgery) | `Controllers/BookingsController.cs`, `Views/Bookings` |
| Web API with ProblemDetails (409 for clashes) | `Controllers/Api/BookingsApiController.cs` |
| Async/await end to end, `CancellationToken` everywhere | services and controllers |
| SQL Server via EF Core 8, indexes for the hot queries | `Data/SchedulerDbContext.cs` |
| Background processing (hosted service, `PeriodicTimer`) — the modern equivalent of a Windows Service | `Services/ReminderWorker.cs` |
| PWA: manifest + network-first service worker for offline viewing | `wwwroot/sw.js`, `wwwroot/manifest.webmanifest` |
| HTML/CSS/vanilla JS, responsive layout | `wwwroot` |
| xUnit tests with `FakeTimeProvider` (time-dependent rules are deterministic) | `tests/` |
| CI/CD: **Jenkinsfile**, **Azure Pipelines**, GitHub Actions | repo root |

## Booking rules

- Durations by service: inspection 30 min, oil 45, tyres 60, brakes 90, diagnostics 120.
- Open 08:00–18:00 UTC; the job must finish by closing.
- At least one hour's notice.
- Heavy vehicles only go into bays that support them.
- Two bookings clash when `startA < endB && startB < endA` (back-to-back is fine).

The same `BookingService` backs both the MVC form and the JSON API, so the rules can't drift apart.

## Run it

```bash
docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=Your_strong_password1 -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
dotnet run --project src/FleetScheduler.Web
dotnet test
```

## How this was built

Portfolio project, built with AI pair-programming (Claude / GitHub Copilot style workflow) and reviewed by me.
