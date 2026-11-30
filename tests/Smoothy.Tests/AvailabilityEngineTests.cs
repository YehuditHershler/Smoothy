using Smoothy.Domain.Availability;
using Xunit;

namespace Smoothy.Tests;

public class AvailabilityEngineTests
{
    private static readonly DateTime Day = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static DateTime At(int hour) => Day.AddHours(hour);

    // חלון עבודה 09:00-18:00, בלי תורים, בלי Buffer
    private static AvailabilityRequest Req(
        double hours, TimeSpan? buffer = null, params TimeRange[] busy) => new(
        WorkingWindows: [new TimeRange(At(9), At(18))],
        BusyRanges: busy,
        ServiceDuration: TimeSpan.FromHours(hours),
        TravelBuffer: buffer ?? TimeSpan.Zero,
        SlotStep: TimeSpan.FromMinutes(30),
        EarliestStart: Day);

    [Fact]
    public void Service_must_end_before_window_closes()
    {
        var starts = AvailabilityEngine.GetAvailableStarts(Req(hours: 4));
        Assert.Equal(At(14), starts.Last()); // 14:00 + 4h = 18:00, המאוחר ביותר האפשרי
    }

    [Fact]
    public void Existing_appointment_blocks_overlapping_starts()
    {
        var busy = new TimeRange(At(12), At(14));
        var starts = AvailabilityEngine.GetAvailableStarts(Req(hours: 2, busy: busy));

        Assert.DoesNotContain(At(11), starts);   // 11-13 חופף
        Assert.Contains(At(10), starts);         // 10-12 נוגע בלבד – מותר
        Assert.Contains(At(14), starts);         // מיד אחרי התור – מותר
    }

    [Fact]
    public void Travel_buffer_is_applied_on_both_sides()
    {
        var busy = new TimeRange(At(12), At(14));
        var starts = AvailabilityEngine.GetAvailableStarts(
            Req(hours: 2, buffer: TimeSpan.FromMinutes(30), busy: busy));

        Assert.DoesNotContain(At(10), starts);   // 10-12 + buffer 30ד' נכנס לתור
        Assert.Contains(At(9), starts);          // 9-11 + buffer מסתיים 11:30 – תקין
    }
}