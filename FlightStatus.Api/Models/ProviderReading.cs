namespace FlightStatus.Api.Models;

/// <summary>
/// Common intermediate shape produced by every <see cref="Providers.IFlightStatusProvider"/>
/// after it has mapped its own raw response into the unified vocabulary (spec.md §2).
/// The selection logic in <see cref="Services.FlightStatusService"/> only ever deals with
/// this type, never with provider-specific raw responses.
/// </summary>
public record ProviderReading
{
    public required string SourceName { get; init; }
    public required FlightStatusCode Status { get; init; }

    public DateTimeOffset? ScheduledDeparture { get; init; }
    public DateTimeOffset? ActualDeparture { get; init; }
    public DateTimeOffset? ScheduledArrival { get; init; }
    public DateTimeOffset? ActualArrival { get; init; }

    // AeroTrack-only fields. QuickFlight readings leave these null.
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }

    public required DateTimeOffset LastUpdatedUtc { get; init; }
}
