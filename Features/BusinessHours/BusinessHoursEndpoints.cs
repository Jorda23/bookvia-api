using Bookvia.Api.Features.BusinessHours.Handlers;
using Bookvia.Api.Features.BusinessHours.Requests;
using Bookvia.Api.Features.BusinessHours.Validators;
using Npgsql;

namespace Bookvia.Api.Features.BusinessHours;

public static class BusinessHoursEndpoints
{
    public static IEndpointRouteBuilder MapBusinessHoursEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/business_hours", async (
            HttpRequest request,
            NpgsqlDataSource database) =>
        {
            var query = new GetBusinessHoursRequest(
                request.Query["order"].FirstOrDefault());
            var error = GetBusinessHoursValidator.Validate(query);
            return error is not null
                ? Results.BadRequest(new { error })
                : await GetBusinessHoursHandler.HandleAsync(query, database);
        });

        return endpoints;
    }
}
