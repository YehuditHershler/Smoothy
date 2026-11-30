namespace Smoothy.Domain.Availability;

/// <summary>
/// טווח זמן חצי-פתוח [Start, End).
/// תור שנגמר ב-12:00 ותור שמתחיל ב-12:00 לא נחשבים חופפים.
/// </summary>
public readonly record struct TimeRange(DateTime Start, DateTime End)
{
    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;
}

/// <summary>
/// קלט למנוע. המנוע "טהור" – אין בו גישה ל-DB, ולכן קל לבדוק אותו ב-Unit Tests.
/// ה-Service אחראי לטעון את הנתונים מה-DB ולהעביר אותם לכאן.
/// כל הזמנים ב-UTC.
/// </summary>
/// <param name="WorkingWindows">חלונות עבודה ליום (שעות עסק פחות הפסקות)</param>
/// <param name="BusyRanges">תורים קיימים + חסימות זמן (תורי בית כבר כוללים Buffer משלהם)</param>
/// <param name="ServiceDuration">משך השירות</param>
/// <param name="TravelBuffer">Buffer נסיעה לשירות בבית הלקוחה; TimeSpan.Zero בסלון</param>
/// <param name="SlotStep">כל כמה זמן מציעים שעת התחלה (למשל 15 דקות)</param>
/// <param name="EarliestStart">לא מציעים שעות שכבר עברו / קרובות מדי</param>
public record AvailabilityRequest(
    IReadOnlyList<TimeRange> WorkingWindows,
    IReadOnlyList<TimeRange> BusyRanges,
    TimeSpan ServiceDuration,
    TimeSpan TravelBuffer,
    TimeSpan SlotStep,
    DateTime EarliestStart);

public static class AvailabilityEngine
{
    /// <summary>מחזיר את כל שעות ההתחלה שבהן אפשר באמת לבצע את השירות.</summary>
    public static IReadOnlyList<DateTime> GetAvailableStarts(AvailabilityRequest req)
    {
        if (req.ServiceDuration <= TimeSpan.Zero || req.SlotStep <= TimeSpan.Zero)
            throw new ArgumentException("Duration and step must be positive.");

        var result = new List<DateTime>();

        foreach (var window in req.WorkingWindows)
        {
            // עוברים על החלון בצעדים קבועים; התור חייב להיגמר לפני סוף החלון
            // (זה מטפל גם בתור שמתחיל/נגמר באמצע חלון עבודה)
            for (var start = window.Start;
                 start + req.ServiceDuration <= window.End;
                 start += req.SlotStep)
            {
                if (start < req.EarliestStart) continue;

                // הטווח שהתור "תופס" בפועל: השירות + Buffer נסיעה משני הצדדים
                var occupied = new TimeRange(
                    start - req.TravelBuffer,
                    start + req.ServiceDuration + req.TravelBuffer);

                // חופף למשהו תפוס? מדלגים.
                if (req.BusyRanges.Any(b => b.Overlaps(occupied))) continue;

                result.Add(start);
            }
        }

        return result;
    }

    /// <summary>
    /// עוזר: המרת תור קיים לטווח תפוס (כולל ה-Buffer ששמור עליו).
    /// </summary>
    public static TimeRange ToBusyRange(DateTime start, DateTime end, TimeSpan buffer)
        => new(start - buffer, end + buffer);
}

/* ------------------------------------------------------------------
 * הגנה אמיתית מפני תורים חופפים (Race Condition):
 * המנוע לבדו לא מספיק – שתי לקוחות יכולות לאשר במקביל.
 * לכן מוסיפים גם אילוץ ברמת ה-DB ב-PostgreSQL (migration):
 *
 *   CREATE EXTENSION IF NOT EXISTS btree_gist;
 *   ALTER TABLE "Appointments" ADD CONSTRAINT no_overlap
 *     EXCLUDE USING gist (
 *       "BusinessId" WITH =,
 *       tstzrange("StartTime", "EndTime") WITH &&
 *     ) WHERE ("Status" <> 'Cancelled');
 *
 * וב-API תופסים את החריגה ומחזירים 409 Conflict.
 * ------------------------------------------------------------------ */