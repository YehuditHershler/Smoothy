using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Smoothy.Api.Dtos;
using Smoothy.Domain.Availability;
using Smoothy.Domain.Entities;
using Smoothy.Infrastructure;


namespace Smoothy.Api.Controllers;

[ApiController]
[Route("api/availability")]
public class AvailabilityController(SmoothyDbContext db, ICurrentBusinessProvider currentBusiness) : ControllerBase
{
    private static readonly TimeSpan SlotStep = TimeSpan.FromMinutes(30);   // בהמשך: הגדרה של העסק
    private static readonly TimeSpan MinLeadTime = TimeSpan.FromHours(1);   // לא קובעים תור לעוד 5 דקות

    // GET /api/availability?serviceId=...&date=2026-11-29&location=1
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AvailableSlotDto>>> Get(
        Guid serviceId, DateOnly date, ServiceLocationType location)
    {
        var businessId = currentBusiness.BusinessId;
        if (businessId is null) return Unauthorized();

       if (location is not (ServiceLocationType.AtBusiness or ServiceLocationType.AtCustomer))
            return BadRequest("location must be 1 (AtBusiness) or 2 (AtCustomer).");

        // ה-Query Filter מבטיח ששירות של עסק אחר יחזור כ"לא נמצא"
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null) return NotFound();

        if (service.LocationType != ServiceLocationType.Both && service.LocationType != location)
            return BadRequest("The service is not available at this location.");

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var travelBuffer = location == ServiceLocationType.AtCustomer
            ? TimeSpan.FromMinutes(service.TravelBufferMinutes ?? 0)
            : TimeSpan.Zero;

        // ---------- אזור הזמן של העסק ----------
        var business = await db.Businesses.FirstAsync(b => b.Id == businessId.Value);
        var tz = TimeZoneInfo.FindSystemTimeZoneById(business.TimeZone);

        // ממיר "תאריך + שעה מקומית" ל-UTC לפי אזור הזמן של העסק
        DateTime ToUtc(DateOnly d, TimeOnly t) =>
            TimeZoneInfo.ConvertTimeToUtc(d.ToDateTime(t, DateTimeKind.Unspecified), tz);

        var dayHours = await db.BusinessHours
            .Where(h => h.DayOfWeek == date.DayOfWeek)
            .ToListAsync();

        // אין שעות ליום הזה (למשל שישי) = העסק סגור
        if (dayHours.Count == 0) return Ok(Array.Empty<AvailableSlotDto>());

        var windows = dayHours
            .Select(h => new TimeRange(ToUtc(date, h.StartTime), ToUtc(date, h.EndTime)))
            .ToList();

        // שוליים של יום לכל צד, כדי לתפוס גם תורים שחוצים חצות
        var from = ToUtc(date, TimeOnly.MinValue).AddDays(-1);
        var to = ToUtc(date.AddDays(1), TimeOnly.MinValue).AddDays(1);

        var appointments = await db.Appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled && a.StartTime < to && a.EndTime > from)
            .Select(a => new { a.StartTime, a.EndTime, a.TravelBufferMinutes })
            .ToListAsync();

        // תור בבית לקוחה "תופס" גם את זמן הנסיעה שלו
        var busy = appointments
            .Select(a => AvailabilityEngine.ToBusyRange(
                a.StartTime, a.EndTime, TimeSpan.FromMinutes(a.TravelBufferMinutes)))
            .ToList();

        var blocks = await db.BlockedTimes
            .Where(b => b.StartTime < to && b.EndTime > from)
            .ToListAsync();
        busy.AddRange(blocks.Select(b => new TimeRange(b.StartTime, b.EndTime)));

        var request = new AvailabilityRequest(
            WorkingWindows: windows,
            BusyRanges: busy,
            ServiceDuration: duration,
            TravelBuffer: travelBuffer,
            SlotStep: SlotStep,
            EarliestStart: DateTime.UtcNow + MinLeadTime);

        var starts = AvailabilityEngine.GetAvailableStarts(request);

        var slots = starts.Select(s =>
        {
            var startUtc = DateTime.SpecifyKind(s, DateTimeKind.Utc);
            var endUtc = startUtc + duration;
            var local = TimeZoneInfo.ConvertTimeFromUtc(startUtc, tz).ToString("HH:mm");
            return new AvailableSlotDto(new DateTimeOffset(startUtc), new DateTimeOffset(endUtc), local);
        }).ToList();

        return Ok(slots);
    }
}