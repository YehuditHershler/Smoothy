using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Smoothy.Api.Dtos;
using Smoothy.Api.Services;
using Smoothy.Domain.Entities;
using Smoothy.Infrastructure;

namespace Smoothy.Api.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController(
    SmoothyDbContext db,
    ICurrentBusinessProvider currentBusiness,
    IAvailabilityService availability) : ControllerBase
{
    /// <summary>POST /api/appointments - קביעת תור (עם בדיקת זמינות חוזרת בשרת).</summary>
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request)
    {
        var businessId = currentBusiness.BusinessId;
        if (businessId is null) return Unauthorized();

        if (request.LocationType is not (ServiceLocationType.AtBusiness or ServiceLocationType.AtCustomer))
            return BadRequest("LocationType must be 1 (AtBusiness) or 2 (AtCustomer).");

        // ה-Query Filter מבטיח שלקוחה/שירות של עסק אחר ייחשבו "לא קיימים"
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId);
        if (customer is null) return BadRequest("Customer not found.");

        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.IsActive);
        if (service is null) return BadRequest("Service not found.");

        if (service.LocationType != ServiceLocationType.Both && service.LocationType != request.LocationType)
            return BadRequest("The service is not available at this location.");

        // בדיקת זמינות חוזרת: אי אפשר לעקוף את הזמינות בבקשה ידנית.
        // התאריך לחישוב הוא התאריך המקומי של העסק, לא ה-UTC
        var startUtc = request.StartTime.UtcDateTime;
        var tz = await availability.GetTimeZoneAsync(businessId.Value);
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(startUtc, tz));

        var result = await availability.GetAsync(businessId.Value, service, request.LocationType, localDate);
        if (!result.Starts.Contains(startUtc))
            return Conflict("The requested time is not available.");

        var appointment = new Appointment
        {
            BusinessId = businessId.Value,
            CustomerId = customer.Id,
            ServiceId = service.Id,
            LocationType = request.LocationType,
            StartTime = startUtc,
            EndTime = startUtc + result.Duration,

            // --- Snapshot בעת ההזמנה: ערכים שנשמרים בתור גם אם השירות ישתנה בעתיד ---
            DurationMinutes = service.DurationMinutes,
            TravelBufferMinutes = request.LocationType == ServiceLocationType.AtCustomer
                ? service.TravelBufferMinutes ?? 0
                : 0,
            Price = service.Price,
            PriceBreakdown = JsonSerializer.Serialize(new { basePrice = service.Price }),

            Status = AppointmentStatus.Confirmed,
        };

        try
        {
            db.Appointments.Add(appointment);
            await db.SaveChangesAsync();
        }
        // שתי בקשות יכולות לעבור את בדיקת הזמינות בו-זמנית; האילוץ ב-DB עוצר את השנייה
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                                           { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            return Conflict("The requested time was just taken. Please choose another time.");
        }

        // לשייך את מה שכבר נטען, כדי ש-FromEntity יוכל לקרוא את השמות
        appointment.Customer = customer;
        appointment.Service = service;

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, AppointmentDto.FromEntity(appointment));
    }

    /// <summary>GET /api/appointments/{id} - תור בודד.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentDto>> GetById(Guid id)
    {
        var appointment = await db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null) return NotFound();

        return Ok(AppointmentDto.FromEntity(appointment));
    }

    /// <summary>
    /// GET /api/appointments?from=...&amp;to=... - תורים בטווח (ליומן).
    /// כברירת מחדל בלי תורים מבוטלים.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> GetAll(
        DateTimeOffset? from, DateTimeOffset? to, bool includeCancelled = false)
    {
        IQueryable<Appointment> query = db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Service);

        if (!includeCancelled)
            query = query.Where(a => a.Status != AppointmentStatus.Cancelled);

        // תור "נוגע" בטווח אם הוא נגמר אחרי תחילתו ומתחיל לפני סופו
        if (from is not null) query = query.Where(a => a.EndTime > from.Value.UtcDateTime);
        if (to is not null) query = query.Where(a => a.StartTime < to.Value.UtcDateTime);

        var appointments = await query.OrderBy(a => a.StartTime).ToListAsync();

        return Ok(appointments.Select(AppointmentDto.FromEntity));
    }
}