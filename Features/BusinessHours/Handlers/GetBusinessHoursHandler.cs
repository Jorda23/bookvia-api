using Bookvia.Api.Features.BusinessHours.Requests;
using Bookvia.Api.Features.BusinessHours.Responses;
using Npgsql;

namespace Bookvia.Api.Features.BusinessHours.Handlers;

internal static class GetBusinessHoursHandler
{
    public static async Task<IResult> HandleAsync(
        GetBusinessHoursRequest request,
        NpgsqlDataSource database)
    {
        var orderBy = request.Order == "day_of_week.desc"
            ? "day_of_week DESC"
            : "day_of_week ASC";

        await using var connection = await database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
             SELECT day_of_week, open_time, close_time, closed
             FROM business_hours
             ORDER BY {orderBy};
             """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        var hours = new List<BusinessHourResponse>();
        while (await reader.ReadAsync())
        {
            hours.Add(new BusinessHourResponse(
                reader.GetInt32(0),
                reader.GetFieldValue<TimeOnly>(1),
                reader.GetFieldValue<TimeOnly>(2),
                reader.GetBoolean(3)));
        }

        return Results.Ok(hours);
    }
}
