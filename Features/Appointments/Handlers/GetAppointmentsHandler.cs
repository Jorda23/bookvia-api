using System.Globalization;
using System.Text.Json;
using Bookvia.Api.Features.Appointments.Requests;
using Bookvia.Api.Features.Appointments.Responses;
using Npgsql;
using NpgsqlTypes;
using Microsoft.AspNetCore.Http;

namespace Bookvia.Api.Features.Appointments.Handlers;

internal static class GetAppointmentsHandler
{
    public static async Task<IResult> HandleAsync(
        GetAppointmentsRequest request,
        NpgsqlDataSource database,
        bool isAdmin)
    {
        var filters = BuildFilters(request, isAdmin);
        if (filters.Error is not null)
        {
            return Results.BadRequest(new { error = filters.Error });
        }

        var orderBy = request.Query["order"].FirstOrDefault() switch
        {
            "starts_at.desc" => "a.starts_at DESC",
            "created_at.desc" when isAdmin => "a.created_at DESC",
            _ => "a.starts_at ASC"
        };

        var sql = isAdmin
            ? $"""
              SELECT a.id, a.service_id, a.customer_name, a.customer_email,
                     a.customer_phone, a.starts_at, a.ends_at, a.status,
                     a.deposit_amount, a.deposit_paid, a.notes, a.reminder_sent_at,
                     a.created_at,
                     jsonb_build_object(
                       'id', s.id, 'name', s.name, 'description', s.description,
                       'duration_minutes', s.duration_minutes, 'price', s.price,
                       'deposit_percent', s.deposit_percent, 'active', s.active,
                       'created_at', s.created_at
                     )::text AS service
              FROM appointments a
              JOIN services s ON s.id = a.service_id
              {filters.WhereSql}
              ORDER BY {orderBy}
              LIMIT 1000;
              """
            : $"""
              SELECT a.starts_at, a.ends_at, a.status
              FROM appointments a
              {filters.WhereSql}
              ORDER BY {orderBy}
              LIMIT 1000;
              """;

        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var parameter in filters.Parameters)
        {
            command.Parameters.Add(parameter);
        }

        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<object>();
        while (await reader.ReadAsync())
        {
            rows.Add(isAdmin
                ? ReadAdminAppointment(reader)
                : ReadAvailability(reader));
        }

        return Results.Ok(rows);
    }

    private static AppointmentAvailabilityResponse ReadAvailability(NpgsqlDataReader reader) =>
        new(
            reader.GetFieldValue<DateTimeOffset>(0),
            reader.GetFieldValue<DateTimeOffset>(1),
            reader.GetString(2));

    private static AppointmentResponse ReadAdminAppointment(NpgsqlDataReader reader)
    {
        using var serviceJson = JsonDocument.Parse(reader.GetString(13));
        var service = serviceJson.RootElement;
        var serviceResponse = new ServiceSummaryResponse(
            service.GetProperty("id").GetGuid(),
            service.GetProperty("name").GetString()!,
            service.GetProperty("description").ValueKind == JsonValueKind.Null
                ? null
                : service.GetProperty("description").GetString(),
            service.GetProperty("duration_minutes").GetInt32(),
            service.GetProperty("price").GetDecimal(),
            service.GetProperty("deposit_percent").GetInt32(),
            service.GetProperty("active").GetBoolean(),
            service.GetProperty("created_at").GetDateTimeOffset());

        return new AppointmentResponse(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetFieldValue<DateTimeOffset>(5),
            reader.GetFieldValue<DateTimeOffset>(6),
            reader.GetString(7),
            reader.GetDecimal(8),
            reader.GetBoolean(9),
            reader.IsDBNull(10) ? null : reader.GetString(10),
            reader.IsDBNull(11) ? null : reader.GetFieldValue<DateTimeOffset>(11),
            reader.GetFieldValue<DateTimeOffset>(12),
            serviceResponse);
    }

    private static AppointmentFilters BuildFilters(GetAppointmentsRequest request, bool isAdmin)
    {
        var query = request.Query;
        var clauses = new List<string>();
        var parameters = new List<NpgsqlParameter>();
        if (!isAdmin)
        {
            clauses.Add("a.status IN ('pending', 'confirmed')");
        }

        foreach (var filter in query["id"])
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                continue;
            }

            if (!filter.StartsWith("eq.", StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParse(filter[3..], out var id))
            {
                return AppointmentFilters.Invalid("Invalid appointment id filter.");
            }

            clauses.Add("a.id = @appointment_id");
            parameters.Add(new NpgsqlParameter("appointment_id", NpgsqlDbType.Uuid)
            {
                Value = id
            });
        }

        foreach (var filter in query["starts_at"])
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                continue;
            }

            var (operatorSql, value) = filter.StartsWith("gte.", StringComparison.OrdinalIgnoreCase)
                ? (">=", filter[4..])
                : filter.StartsWith("lt.", StringComparison.OrdinalIgnoreCase)
                    ? ("<", filter[3..])
                    : filter.StartsWith("eq.", StringComparison.OrdinalIgnoreCase)
                        ? ("=", filter[3..])
                        : (string.Empty, string.Empty);

            if (string.IsNullOrEmpty(operatorSql) || !TryParseTimestamp(value, out var timestamp))
            {
                return AppointmentFilters.Invalid("Invalid starts_at filter.");
            }

            var parameterName = "starts_at_" + parameters.Count;
            clauses.Add($"a.starts_at {operatorSql} @{parameterName}");
            parameters.Add(new NpgsqlParameter(parameterName, NpgsqlDbType.TimestampTz)
            {
                Value = timestamp
            });
        }

        foreach (var filter in query["status"])
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                continue;
            }

            if (filter.StartsWith("in.(", StringComparison.OrdinalIgnoreCase) &&
                filter.EndsWith(')'))
            {
                var statuses = filter[4..^1]
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (statuses.Length == 0 || statuses.Any(status => !IsValidStatus(status)))
                {
                    return AppointmentFilters.Invalid("Invalid status filter.");
                }

                clauses.Add("a.status = ANY(@statuses)");
                parameters.Add(new NpgsqlParameter("statuses", NpgsqlDbType.Array | NpgsqlDbType.Text)
                {
                    Value = statuses
                });
            }
            else if (filter.StartsWith("eq.", StringComparison.OrdinalIgnoreCase) &&
                     IsValidStatus(filter[3..]))
            {
                var parameterName = "status_" + parameters.Count;
                clauses.Add($"a.status = @{parameterName}");
                parameters.Add(new NpgsqlParameter(parameterName, NpgsqlDbType.Text)
                {
                    Value = filter[3..]
                });
            }
            else
            {
                return AppointmentFilters.Invalid("Invalid status filter.");
            }
        }

        return new AppointmentFilters(
            clauses.Count == 0 ? string.Empty : "WHERE " + string.Join(" AND ", clauses),
            parameters,
            null);
    }

    private static bool TryParseTimestamp(string value, out DateTime valueUtc)
    {
        if (DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var timestamp))
        {
            valueUtc = timestamp.UtcDateTime;
            return true;
        }

        valueUtc = default;
        return false;
    }

    private static bool IsValidStatus(string status) =>
        status is "pending" or "confirmed" or "cancelled" or "completed";

    private sealed record AppointmentFilters(
        string WhereSql,
        List<NpgsqlParameter> Parameters,
        string? Error)
    {
        public static AppointmentFilters Invalid(string error) => new(string.Empty, [], error);
    }
}
