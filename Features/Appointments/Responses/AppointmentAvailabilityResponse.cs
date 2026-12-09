namespace Bookvia.Api.Features.Appointments.Responses;

public sealed record AppointmentAvailabilityResponse(
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status);
