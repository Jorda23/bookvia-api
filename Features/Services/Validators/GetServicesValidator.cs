using Bookvia.Api.Features.Services.Requests;

namespace Bookvia.Api.Features.Services.Validators;

internal static class GetServicesValidator
{
    private static readonly HashSet<string> ValidOrders =
    [
        "name.asc",
        "name.desc",
        "price.asc",
        "price.desc",
        "duration_minutes.asc"
    ];

    public static string? Validate(GetServicesRequest request)
    {
        if (request.Active is not null and not ("eq.true" or "eq.false"))
        {
            return "active must be eq.true or eq.false.";
        }

        if (request.Order is not null && !ValidOrders.Contains(request.Order))
        {
            return "Unsupported services order.";
        }

        return null;
    }
}
