using Bookvia.Api.Features.BusinessHours.Requests;

namespace Bookvia.Api.Features.BusinessHours.Validators;

internal static class GetBusinessHoursValidator
{
    public static string? Validate(GetBusinessHoursRequest request) =>
        request.Order is null or "day_of_week.asc" or "day_of_week.desc"
            ? null
            : "Unsupported business hours order.";
}
