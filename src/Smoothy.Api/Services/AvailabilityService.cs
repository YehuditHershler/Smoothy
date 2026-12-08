using Microsoft.EntityFrameworkCore;
using Smoothy.Domain.Availability;
using Smoothy.Domain.Entities;
using Smoothy.Infrastructure;

namespace Smoothy.Api.Services;

/// <summary>תוצאת חישוב זמינות: שעות התחלה ב-UTC, אזור הזמן של העסק ומשך השירות.</summary>
public record AvailabilityResult(IReadOnlyList<DateTime> Starts, TimeZoneInfo TimeZone, TimeSpan Duration);

public interface IAvailabilityService
{
    Task<TimeZoneInfo> GetTimeZoneAsync(Guid businessId);

    Task<AvailabilityResult> GetAsync(
        Guid businessId, Service service, ServiceLocationType location, DateOnly date);
}

/// <summary>
/// כל לוגיקת הזמינות במקום אחד. שני Controllers משתמשים בה:
/// Availability (להצגת שעות פנויות) ו-Appointments (לבדיקה חוזרת לפני שמירת תור).
/// כך אי אפשר שהם "יחשבו אחרת", וזה בדיוק העיקרון מהמפרט:
/// השרת הוא מקור האמת לזמינות.
/// </summary>
public class AvailabilityService(SmoothyDbContext db) : IAvailabilityService
{
    private static readonly TimeSpan SlotStep = TimeSpan.FromMinutes(30);   // בהמשך: הגדרה של העסק
    private static readonly TimeSpan MinLeadTime = TimeSpan.FromHours(1);   // לא קובעים תור לעוד 5 דקות

    public async Task<TimeZoneInfo> GetTimeZoneAsync(Guid businessId)
    {
        var business = await db.Businesses.FirstAsync(b => b.Id == businessId);
        return TimeZoneInfo.FindSystemTimeZoneById(business.TimeZone);
    }

    public async Task<AvailabilityResult> GetAsync(
        Guid businessId, Service service, ServiceLocationType location, DateOnly date)
    {
        var tz = await GetTimeZoneAsync(businessId);
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var travelBuffer = location == ServiceLocationType.AtCustomer
            ? TimeSpan.FromMinutes(service.TravelBufferMinutes ?? 0)
            : TimeSpan.Zero;

        // ממיר "תאריך + שעה מקומית" ל-UTC לפי אזור הזמן של העסק
        DateTime ToUtc(DateOnly d, TimeOnly t) =>
            TimeZoneInfo.ConvertTimeToUtc(d.ToDateTime(t, DateTimeKind.Unspecified), tz);

        // חלונות העבודה של היום
        var dayHours = await db.BusinessHours
            .Where(h => h.DayOfWeek == date.DayOfWeek)
            .ToListAsync();

        // אין שעות ליום הזה = העסק סגור
        if (dayHours.Count == 0) return new AvailabilityResult([], tz, duration);

        var windows = dayHours
            .Select(h => new TimeRange(ToUtc(date, h.StartTime), ToUtc(date, h.EndTime)))
            .ToList();

        // טווחים תפוסים. שוליים של יום לכל צד, כדי לתפוס גם תורים שחוצים חצות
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

        var starts = AvailabilityEngine.GetAvailableStarts(request)
            .Select(s => DateTime.SpecifyKind(s, DateTimeKind.Utc))
            .ToList();

        return new AvailabilityResult(starts, tz, duration);
    }
}