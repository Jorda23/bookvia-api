namespace Bookvia.Api.Features.Appointments.Responses;

public sealed record AppointmentResponse(
    Guid Id,
    Guid ServiceId,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    decimal DepositAmount,
    bool DepositPaid,
    string? Notes,
    DateTimeOffset? ReminderSentAt,
    DateTimeOffset CreatedAt,
    ServiceSummaryResponse Service);

public sealed record ServiceSummaryResponse(
    Guid Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    int DepositPercent,
    bool Active,
    DateTimeOffset CreatedAt);
