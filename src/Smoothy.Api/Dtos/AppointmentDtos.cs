using Smoothy.Domain.Entities;

namespace Smoothy.Api.Dtos;

/// <summary>
/// מה שהלקוח שולח כדי לקבוע תור. בכוונה אין כאן מחיר, משך או סטטוס:
/// כל אלה נקבעים בשרת (מקור האמת), ולא נלקחים מהבקשה.
/// </summary>
public record CreateAppointmentRequest(
    Guid CustomerId,
    Guid ServiceId,
    ServiceLocationType LocationType,
    DateTimeOffset StartTime);

public record AppointmentDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    Guid ServiceId,
    string ServiceName,
    ServiceLocationType LocationType,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? CancellationReason)
{
    /// <summary>דורש שה-Customer וה-Service ייטענו (Include), כי השמות באים מהם.</summary>
    public static AppointmentDto FromEntity(Appointment a) => new(
        a.Id, a.CustomerId, a.Customer.FullName,
        a.ServiceId, a.Service.Name, a.LocationType,
        a.StartTime, a.EndTime,           // DateTime ב-UTC, ממיר אוטומטית ל-DateTimeOffset
        a.DurationMinutes, a.Price, a.Status, a.CancellationReason);
}