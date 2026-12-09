namespace Bookvia.Api.Features.BusinessHours.Responses;

public sealed record BusinessHourResponse(
    int DayOfWeek,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool Closed);
