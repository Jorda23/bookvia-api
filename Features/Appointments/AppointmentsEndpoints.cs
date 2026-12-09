using Bookvia.Api.Features.Appointments.Handlers;
using Bookvia.Api.Features.Appointments.Requests;
using Bookvia.Api.Features.Appointments.Validators;
using Bookvia.Api.Infrastructure.Security;
using Npgsql;

namespace Bookvia.Api.Features.Appointments;

public static class AppointmentsEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentsEndpoints(
        this IEndpointRouteBuilder endpoints,
        string? adminToken)
    {
        endpoints.MapGet("/appointments", async (
            HttpRequest request,
            NpgsqlDataSource database) =>
        {
            var query = new GetAppointmentsRequest(request.Query);
            var isAdmin = AdminAuthorization.IsAuthorized(request, adminToken);
            var error = GetAppointmentsValidator.Validate(query, isAdmin);
            return error is not null
                ? Results.StatusCode(StatusCodes.Status403Forbidden)
                : await GetAppointmentsHandler.HandleAsync(query, database, isAdmin);
        });

        endpoints.MapPost("/appointments", async (
            CreateAppointmentRequest request,
            NpgsqlDataSource database) =>
        {
            var error = CreateAppointmentValidator.Validate(request);
            return error is not null
                ? Results.BadRequest(new { error })
                : await CreateAppointmentHandler.HandleAsync(request, database);
        });

        endpoints.MapPatch("/appointments", (
            HttpRequest request,
            UpdateAppointmentRequest update,
            NpgsqlDataSource database) =>
            UpdateAppointmentHandler.HandleAsync(
                request,
                update,
                database,
                adminToken));

        return endpoints;
    }
}
