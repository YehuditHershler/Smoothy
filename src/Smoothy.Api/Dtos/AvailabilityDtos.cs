using Smoothy.Domain.Entities;

namespace Smoothy.Api.Dtos;

public record AvailableSlotDto(DateTimeOffset StartTime, DateTimeOffset EndTime, string LocalStart);