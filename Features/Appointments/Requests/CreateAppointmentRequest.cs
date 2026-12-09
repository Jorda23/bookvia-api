using System.Text.Json.Serialization;

namespace Bookvia.Api.Features.Appointments.Requests;

public sealed record CreateAppointmentRequest(
    [property: JsonPropertyName("service_id")] Guid ServiceId,
    [property: JsonPropertyName("customer_name")] string CustomerName,
    [property: JsonPropertyName("customer_email")] string CustomerEmail,
    [property: JsonPropertyName("customer_phone")] string CustomerPhone,
    [property: JsonPropertyName("starts_at")] DateTimeOffset StartsAt,
    [property: JsonPropertyName("notes")] string? Notes);
