using Bookvia.Api.Features.Appointments.Requests;

namespace Bookvia.Api.Features.Appointments.Validators;

internal static class CreateAppointmentValidator
{
    public static string? Validate(CreateAppointmentRequest request)
    {
        if (request.ServiceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.CustomerName) ||
            request.CustomerName.Trim().Length > 120 ||
            string.IsNullOrWhiteSpace(request.CustomerEmail) ||
            request.CustomerEmail.Trim().Length > 254 ||
            !request.CustomerEmail.Contains('@') ||
            string.IsNullOrWhiteSpace(request.CustomerPhone) ||
            request.CustomerPhone.Trim().Length > 40 ||
            request.StartsAt <= DateTimeOffset.UtcNow ||
            request.Notes is { Length: > 2000 })
        {
            return "Invalid appointment details.";
        }

        return null;
    }
}
