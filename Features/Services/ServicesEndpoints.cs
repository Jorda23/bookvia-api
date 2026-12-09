using Bookvia.Api.Features.Services.Handlers;
using Bookvia.Api.Features.Services.Requests;
using Bookvia.Api.Features.Services.Validators;
using Bookvia.Api.Infrastructure.Security;
using Npgsql;

namespace Bookvia.Api.Features.Services;

public static class ServicesEndpoints
{
    public static IEndpointRouteBuilder MapServicesEndpoints(
        this IEndpointRouteBuilder endpoints,
        string? adminToken)
    {
        endpoints.MapGet("/services", async (
            HttpRequest request,
            NpgsqlDataSource database) =>
        {
            var query = new GetServicesRequest(
                request.Query["active"].FirstOrDefault(),
                request.Query["order"].FirstOrDefault());
            var error = GetServicesValidator.Validate(query);
            return error is not null
                ? Results.BadRequest(new { error })
                : await GetServicesHandler.HandleAsync(
                    query,
                    database,
                    AdminAuthorization.IsAuthorized(request, adminToken));
        });

        return endpoints;
    }
}
