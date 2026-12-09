using Npgsql;
using NpgsqlTypes;
using Bookvia.Api.Features.Appointments.Requests;
using Bookvia.Api.Features.Appointments.Responses;

namespace Bookvia.Api.Features.Appointments.Handlers;

internal static class CreateAppointmentHandler
{
    public static async Task<IResult> HandleAsync(
        CreateAppointmentRequest request,
        NpgsqlDataSource database)
    {
        const string sql = """
            INSERT INTO appointments (
                service_id, customer_name, customer_email, customer_phone,
                starts_at, ends_at, status, deposit_amount, deposit_paid,
                notes, created_at
            )
            SELECT s.id, @customer_name, @customer_email, @customer_phone,
                   @starts_at,
                   @starts_at + make_interval(mins => s.duration_minutes),
                   'pending',
                   round(s.price * s.deposit_percent / 100, 2),
                   false, @notes, now()
            FROM services s
            WHERE s.id = @service_id AND s.active = true
            RETURNING id, starts_at, ends_at, status, deposit_amount;
            """;

        try
        {
            await using var connection = await database.OpenConnectionAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("service_id", request.ServiceId);
            command.Parameters.AddWithValue("customer_name", request.CustomerName.Trim());
            command.Parameters.AddWithValue("customer_email", request.CustomerEmail.Trim().ToLowerInvariant());
            command.Parameters.AddWithValue("customer_phone", request.CustomerPhone.Trim());
            command.Parameters.AddWithValue(
                "starts_at",
                NpgsqlDbType.TimestampTz,
                request.StartsAt.ToUniversalTime());
            object notes = string.IsNullOrWhiteSpace(request.Notes)
                ? DBNull.Value
                : request.Notes.Trim();
            command.Parameters.AddWithValue("notes", notes);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return Results.UnprocessableEntity(new { error = "Service is unavailable." });
            }

            var appointment = new AppointmentCreatedResponse(
                reader.GetGuid(0),
                reader.GetFieldValue<DateTimeOffset>(1),
                reader.GetFieldValue<DateTimeOffset>(2),
                reader.GetString(3),
                reader.GetDecimal(4));

            return Results.Created("/appointments", appointment);
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.ExclusionViolation)
        {
            return Results.Conflict(new { error = "The selected time is no longer available." });
        }
    }
}
