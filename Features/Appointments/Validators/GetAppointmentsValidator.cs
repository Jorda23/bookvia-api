using Bookvia.Api.Features.Appointments.Requests;

namespace Bookvia.Api.Features.Appointments.Validators;

internal static class GetAppointmentsValidator
{
    private static readonly HashSet<string> PublicFields =
        ["starts_at", "ends_at", "status"];

    public static string? Validate(GetAppointmentsRequest request, bool isAdmin)
    {
        var select = request.Query["select"].FirstOrDefault();
        if (!isAdmin && select is not null &&
            select.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Any(field => !PublicFields.Contains(field)))
        {
            return "Public appointment reads only allow availability fields.";
        }

        return null;
    }
}
