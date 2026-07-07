namespace FlightStatus.Api.Models;

/// <summary>
/// The unified result returned by GET /flights/status, per spec.md §1.2.
/// Shape is identical regardless of which provider (if any) supplied the data.
/// </summary>
public record FlightStatusResult
{
    public required string FlightNumber { get; init; }
    public required string Date { get; init; } // yyyy-MM-dd, echoes the request

    public required FlightStatusCode Status { get; init; }
    public required string Message { get; init; }

    public DateTimeOffset? ScheduledDeparture { get; init; }
    public DateTimeOffset? ActualDeparture { get; init; }
    public DateTimeOffset? ScheduledArrival { get; init; }
    public DateTimeOffset? ActualArrival { get; init; }

    // AeroTrack-only fields; null when sourced from QuickFlight or when no provider responded.
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }

    /// <summary>"AeroTrack" | "QuickFlight" | "None"</summary>
    public required string Source { get; init; }
    public DateTimeOffset? LastUpdatedUtc { get; init; }
}
