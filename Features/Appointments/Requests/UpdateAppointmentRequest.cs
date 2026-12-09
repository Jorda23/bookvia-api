using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bookvia.Api.Features.Appointments.Requests;

public sealed record UpdateAppointmentRequest
{
    [JsonPropertyName("status")]
    public JsonElement Status { get; init; }

    [JsonPropertyName("deposit_paid")]
    public JsonElement DepositPaid { get; init; }

    [JsonPropertyName("reminder_sent_at")]
    public JsonElement ReminderSentAt { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalFields { get; init; }
}
