using System.Text.Json.Serialization;
using FlightStatus.Api.Providers;
using FlightStatus.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLogging();

// Serialize enums (FlightStatusCode) as strings so the JSON contract matches spec.md
// §5, e.g. "status": "Delayed" rather than a raw integer.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Provider abstraction: endpoint/service depend only on IFlightStatusProvider.
// Both concrete stubs are registered here via DI - nothing downstream references
// AeroTrackProvider or QuickFlightProvider directly.
builder.Services.AddSingleton<IFlightStatusProvider, AeroTrackProvider>();
builder.Services.AddSingleton<IFlightStatusProvider, QuickFlightProvider>();
builder.Services.AddSingleton<FlightStatusService>();

const string CorsPolicy = "AllowFrontendDev";
builder.Services.AddCors(options =>
{
    // Dev-only permissive CORS so the Angular dev server (localhost:4200) can call the API.
    // Tightened per environment in a real deployment.
    options.AddPolicy(CorsPolicy, policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

app.UseCors(CorsPolicy);

app.MapGet("/flights/status", async (
        string? flightNumber,
        string? date,
        FlightStatusService service,
        ILogger<Program> logger,
        CancellationToken ct) =>
    {
        if (string.IsNullOrWhiteSpace(flightNumber))
        {
            return Results.BadRequest(new { error = "flightNumber is required" });
        }

        if (string.IsNullOrWhiteSpace(date) ||
            !DateOnly.TryParseExact(date, "yyyy-MM-dd", out var parsedDate))
        {
            return Results.BadRequest(new { error = "date is required and must be yyyy-MM-dd" });
        }

        logger.LogInformation("Flight status requested for {FlightNumber} on {Date}.", flightNumber, date);

        var result = await service.GetStatusAsync(flightNumber.Trim(), parsedDate, ct);
        return Results.Ok(result);
    })
    .WithName("GetFlightStatus");

app.Run();

// Exposed for WebApplicationFactory-based integration tests in FlightStatus.Tests.
public partial class Program { }
