namespace Bookvia.Api.Features.Services.Responses;

public sealed record ServiceResponse(
    Guid Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    int DepositPercent,
    bool Active,
    DateTimeOffset CreatedAt);
