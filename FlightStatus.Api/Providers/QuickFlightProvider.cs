using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Stub implementation of QuickFlight: minimal responses, own field naming (spec.md §1.3).
/// Only status + scheduled times — no gate, terminal, delay reason, or actual times.
/// Deterministic, hardcoded fixture data — no real network calls.
/// </summary>
public class QuickFlightProvider : IFlightStatusProvider
{
    public string Name => "QuickFlight";

    // QuickFlight's own raw shape — never leaves this class.
    private sealed record QuickFlightResponse(
        string Flight,
        string Status,             // OK | LATE | CANCELLED | other
        TimeSpan DepartureScheduledOffset,
        TimeSpan ArrivalScheduledOffset,
        TimeSpan LastUpdatedOffset);

    private static readonly Dictionary<string, QuickFlightResponse> Fixtures = new()
    {
        // AT101: QuickFlight also has a reading, but it's older than AeroTrack's -> AeroTrack wins.
        ["AT101"] = new("AT101", "OK",
            DepartureScheduledOffset: TimeSpan.FromHours(9), ArrivalScheduledOffset: TimeSpan.FromHours(11),
            LastUpdatedOffset: TimeSpan.FromHours(8.9)),

        ["QF202"] = new("QF202", "OK",
            DepartureScheduledOffset: TimeSpan.FromHours(6), ArrivalScheduledOffset: TimeSpan.FromHours(8.25),
            LastUpdatedOffset: TimeSpan.FromHours(6.05)),

        // DV404: QuickFlight only knows "LATE" (no divert concept) and its timestamp is older
        // than AeroTrack's -> AeroTrack's Diverted reading wins in selection.
        ["DV404"] = new("DV404", "LATE",
            DepartureScheduledOffset: TimeSpan.FromHours(7), ArrivalScheduledOffset: TimeSpan.FromHours(10),
            LastUpdatedOffset: TimeSpan.FromHours(7.2)),

        ["ER500"] = new("ER500", "OK",
            DepartureScheduledOffset: TimeSpan.FromHours(12), ArrivalScheduledOffset: TimeSpan.FromHours(14),
            LastUpdatedOffset: TimeSpan.FromHours(11.9)),

        // AT303, ZZ999: QuickFlight has no data for these flights (not in fixtures -> null).
    };

    public Task<ProviderReading?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct)
    {
        var key = flightNumber.Trim().ToUpperInvariant();

        if (!Fixtures.TryGetValue(key, out var raw))
        {
            return Task.FromResult<ProviderReading?>(null);
        }

        var baseUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var reading = new ProviderReading
        {
            SourceName = Name,
            Status = MapStatus(raw.Status),
            ScheduledDeparture = new DateTimeOffset(baseUtc + raw.DepartureScheduledOffset, TimeSpan.Zero),
            ActualDeparture = null, // QuickFlight never reports actual times
            ScheduledArrival = new DateTimeOffset(baseUtc + raw.ArrivalScheduledOffset, TimeSpan.Zero),
            ActualArrival = null,
            Terminal = null,       // QuickFlight-only fields are always null
            Gate = null,
            DelayReason = null,
            LastUpdatedUtc = new DateTimeOffset(baseUtc + raw.LastUpdatedOffset, TimeSpan.Zero)
        };

        return Task.FromResult<ProviderReading?>(reading);
    }

    // spec.md §3 — QuickFlight status mapping table. QuickFlight has no concept of
    // "Diverted"; anything it doesn't recognise maps to Unknown rather than being guessed.
    private static FlightStatusCode MapStatus(string status) => status switch
    {
        "OK" => FlightStatusCode.OnTime,
        "LATE" => FlightStatusCode.Delayed,
        "CANCELLED" => FlightStatusCode.Cancelled,
        _ => FlightStatusCode.Unknown
    };
}
