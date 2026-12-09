using System.Text.Json;
using Bookvia.Api.Features.Appointments;
using Bookvia.Api.Features.BusinessHours;
using Bookvia.Api.Features.Services;
using Bookvia.Api.Infrastructure.Persistence;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

var connectionString = GetConnectionString(builder.Configuration);
var database = NpgsqlDataSource.Create(connectionString);
builder.Services.AddSingleton(database);

var adminToken = builder.Configuration["BOOKVIA_ADMIN_TOKEN"]
    ?? Environment.GetEnvironmentVariable("BOOKVIA_ADMIN_TOKEN");

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();
await DatabaseMigrator.ApplyPendingAsync(database);
app.UseCors();
app.MapGet("/health", () => Results.Ok(new { status = "ok", application = "Bookvia" }));
app.MapServicesEndpoints(adminToken);
app.MapBusinessHoursEndpoints();
app.MapAppointmentsEndpoints(adminToken);
app.Run();

static string GetConnectionString(IConfiguration configuration)
{
    var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
    if (!string.IsNullOrWhiteSpace(databaseUrl))
    {
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Prefer
        }.ConnectionString;
    }

    return configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Set DATABASE_URL or ConnectionStrings:DefaultConnection.");
}
