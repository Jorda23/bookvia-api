using System.Globalization;
using System.Text.Json;
using Bookvia.Api.Features.Appointments.Requests;

namespace Bookvia.Api.Features.Appointments.Validators;

internal static class UpdateAppointmentValidator
{
    public static string? Validate(UpdateAppointmentRequest request)
    {
        if (request.AdditionalFields is { Count: > 0 })
        {
            return "Appointment updates contain unsupported fields.";
        }

        if (request.Status.ValueKind != JsonValueKind.Undefined &&
            (request.Status.ValueKind != JsonValueKind.String ||
             !IsValidStatus(request.Status.GetString())))
        {
            return "Invalid appointment status.";
        }

        if (request.DepositPaid.ValueKind != JsonValueKind.Undefined &&
            request.DepositPaid.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return "deposit_paid must be a boolean.";
        }

        if (request.ReminderSentAt.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null) &&
            (request.ReminderSentAt.ValueKind != JsonValueKind.String ||
             !DateTimeOffset.TryParse(
                 request.ReminderSentAt.GetString(),
                 CultureInfo.InvariantCulture,
                 DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                 out _)))
        {
            return "Invalid reminder_sent_at value.";
        }

        return request.Status.ValueKind == JsonValueKind.Undefined &&
            request.DepositPaid.ValueKind == JsonValueKind.Undefined &&
            request.ReminderSentAt.ValueKind == JsonValueKind.Undefined
                ? "No appointment fields were provided."
                : null;
    }

    private static bool IsValidStatus(string? status) =>
        status is "pending" or "confirmed" or "cancelled" or "completed";
}
