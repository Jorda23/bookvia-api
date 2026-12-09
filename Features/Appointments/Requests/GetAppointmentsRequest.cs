using Microsoft.AspNetCore.Http;

namespace Bookvia.Api.Features.Appointments.Requests;

public sealed record GetAppointmentsRequest(IQueryCollection Query);
