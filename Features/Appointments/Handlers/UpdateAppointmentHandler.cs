using System.Globalization;
using System.Text.Json;
using Bookvia.Api.Features.Appointments.Requests;
using Bookvia.Api.Features.Appointments.Validators;
using Bookvia.Api.Infrastructure.Security;
using Npgsql;
using NpgsqlTypes;

namespace Bookvia.Api.Features.Appointments.Handlers;

internal static class UpdateAppointmentHandler
{
    public static async Task<IResult> HandleAsync(
        HttpRequest request,
        UpdateAppointmentRequest update,
        NpgsqlDataSource database,
        string? adminToken)
    {
        if (!AdminAuthorization.IsAuthorized(request, adminToken))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var idFilter = request.Query["id"].FirstOrDefault();
        if (idFilter is null ||
            !idFilter.StartsWith("eq.", StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParse(idFilter[3..], out var appointmentId))
        {
            return Results.BadRequest(new { error = "Expected id=eq.<uuid>." });
        }

        var validationError = UpdateAppointmentValidator.Validate(update);
        if (validationError is not null)
        {
            return Results.BadRequest(new { error = validationError });
        }

        var assignments = new List<string>();
        var parameters = new List<NpgsqlParameter>();

        if (update.Status.ValueKind == JsonValueKind.String)
        {
            AddParameter("status", update.Status.GetString()!, NpgsqlDbType.Text);
            assignments.Add("status = @status");
        }

        if (update.DepositPaid.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            AddParameter("deposit_paid", update.DepositPaid.GetBoolean(), NpgsqlDbType.Boolean);
            assignments.Add("deposit_paid = @deposit_paid");
        }

        if (update.ReminderSentAt.ValueKind == JsonValueKind.Null)
        {
            assignments.Add("reminder_sent_at = NULL");
        }
        else if (update.ReminderSentAt.ValueKind == JsonValueKind.String)
        {
            DateTimeOffset.TryParse(
                update.ReminderSentAt.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var reminderAt);
            AddParameter("reminder_sent_at", reminderAt.UtcDateTime, NpgsqlDbType.TimestampTz);
            assignments.Add("reminder_sent_at = @reminder_sent_at");
        }

        await using var connection = await database.OpenConnectionAsync();
        var sql = "UPDATE appointments SET " +
            string.Join(", ", assignments) +
            " WHERE id = @id;";
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        command.Parameters.AddWithValue("id", appointmentId);
        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows == 0 ? Results.NotFound() : Results.NoContent();

        void AddParameter(string name, object value, NpgsqlDbType type)
        {
            parameters.Add(new NpgsqlParameter(name, type) { Value = value });
        }
    }
}
