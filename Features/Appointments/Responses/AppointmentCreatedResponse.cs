namespace Bookvia.Api.Features.Appointments.Responses;

public sealed record AppointmentCreatedResponse(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    decimal DepositAmount);
