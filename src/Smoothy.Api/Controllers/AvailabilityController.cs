using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Smoothy.Api.Dtos;
using Smoothy.Api.Services;
using Smoothy.Domain.Entities;
using Smoothy.Infrastructure;

namespace Smoothy.Api.Controllers;

[ApiController]
[Route("api/availability")]
public class AvailabilityController(
    SmoothyDbContext db,
    ICurrentBusinessProvider currentBusiness,
    IAvailabilityService availability) : ControllerBase
{
    /// <summary>
    /// GET /api/availability?serviceId=...&amp;date=2026-12-06&amp;location=1
    /// מחזיר את שעות ההתחלה הפנויות ליום מסוים.
    /// </summary>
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

        var result = await availability.GetAsync(businessId.Value, service, location, date);

        var slots = result.Starts.Select(startUtc => new AvailableSlotDto(
            new DateTimeOffset(startUtc),
            new DateTimeOffset(startUtc + result.Duration),
            TimeZoneInfo.ConvertTimeFromUtc(startUtc, result.TimeZone).ToString("HH:mm")))
            .ToList();

        return Ok(slots);
    }
}