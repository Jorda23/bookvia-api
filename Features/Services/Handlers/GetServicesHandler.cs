using Bookvia.Api.Features.Services.Requests;
using Bookvia.Api.Features.Services.Responses;
using Npgsql;

namespace Bookvia.Api.Features.Services.Handlers;

internal static class GetServicesHandler
{
    public static async Task<IResult> HandleAsync(
        GetServicesRequest request,
        NpgsqlDataSource database,
        bool isAdmin)
    {
        var activeCondition = !isAdmin
            ? "active = true"
            : request.Active switch
            {
                "eq.true" => "active = true",
                "eq.false" => "active = false",
                _ => null
            };
        var orderBy = request.Order switch
        {
            "name.asc" => "name ASC",
            "name.desc" => "name DESC",
            "price.desc" => "price DESC",
            "duration_minutes.asc" => "duration_minutes ASC",
            _ => "price ASC"
        };
        var sql = $"""
            SELECT id, name, description, duration_minutes, price,
                   deposit_percent, active, created_at
            FROM services
            {(activeCondition is null ? string.Empty : "WHERE " + activeCondition)}
            ORDER BY {orderBy};
            """;

        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var services = new List<ServiceResponse>();
        while (await reader.ReadAsync())
        {
            services.Add(new ServiceResponse(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetInt32(3),
                reader.GetDecimal(4),
                reader.GetInt32(5),
                reader.GetBoolean(6),
                reader.GetFieldValue<DateTimeOffset>(7)));
        }

        return Results.Ok(services);
    }
}
