using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Stub implementation of AeroTrack: verbose responses, own field naming (spec.md §1.3),
/// full detail (terminal/gate/delay reason). Deterministic, hardcoded fixture data —
/// no real network calls, per challenge ground rules.
/// </summary>
public class AeroTrackProvider : IFlightStatusProvider
{
    public string Name => "AeroTrack";

    // AeroTrack's own raw shape — never leaves this class.
    private sealed record AeroTrackResponse(
        string FlightNo,
        string StatusCode,          // ON_TIME | DELAYED | CANCELLED | DIVERTED | other
        TimeSpan SchedDepOffset,
        TimeSpan? ActualDepOffset,
        TimeSpan SchedArrOffset,
        TimeSpan? ActualArrOffset,
        string? TerminalCode,
        string? GateCode,
        string? DelayReasonText,
        TimeSpan LastUpdatedOffset);

    // Deterministic fixtures keyed by flight number (upper-cased). Offsets are relative
    // to midnight UTC on the requested date, so results stay coherent for any date passed in.
    private static readonly Dictionary<string, AeroTrackResponse> Fixtures = new()
    {
        ["AT101"] = new("AT101", "DELAYED",
            SchedDepOffset: TimeSpan.FromHours(9), ActualDepOffset: TimeSpan.FromHours(9.7),
            SchedArrOffset: TimeSpan.FromHours(11), ActualArrOffset: null,
            TerminalCode: "3", GateCode: "B12", DelayReasonText: "Air traffic control",
            LastUpdatedOffset: TimeSpan.FromHours(9.75)),

        ["AT303"] = new("AT303", "CANCELLED",
            SchedDepOffset: TimeSpan.FromHours(14), ActualDepOffset: null,
            SchedArrOffset: TimeSpan.FromHours(16.5), ActualArrOffset: null,
            TerminalCode: "1", GateCode: null, DelayReasonText: null,
            LastUpdatedOffset: TimeSpan.FromHours(13)),

        ["DV404"] = new("DV404", "DIVERTED",
            SchedDepOffset: TimeSpan.FromHours(7), ActualDepOffset: TimeSpan.FromHours(7.1),
            SchedArrOffset: TimeSpan.FromHours(10), ActualArrOffset: TimeSpan.FromHours(9.5),
            TerminalCode: "2", GateCode: "A4", DelayReasonText: "Diverted due to weather",
            LastUpdatedOffset: TimeSpan.FromHours(9.6)),

        // ER500: AeroTrack simulates an outage for this flight — GetStatusAsync throws.

        // QF202, ZZ999: AeroTrack has no data for these flights (not in fixtures -> null).
    };

    public Task<ProviderReading?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct)
    {
        var key = flightNumber.Trim().ToUpperInvariant();

        if (key == "ER500")
        {
            // Simulated provider outage, e.g. timeout / 5xx from the upstream provider.
            throw new InvalidOperationException("AeroTrack: simulated upstream failure for ER500.");
        }

        if (!Fixtures.TryGetValue(key, out var raw))
        {
            return Task.FromResult<ProviderReading?>(null);
        }

        var baseUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var reading = new ProviderReading
        {
            SourceName = Name,
            Status = MapStatus(raw.StatusCode),
            ScheduledDeparture = new DateTimeOffset(baseUtc + raw.SchedDepOffset, TimeSpan.Zero),
            ActualDeparture = raw.ActualDepOffset is { } dep ? new DateTimeOffset(baseUtc + dep, TimeSpan.Zero) : null,
            ScheduledArrival = new DateTimeOffset(baseUtc + raw.SchedArrOffset, TimeSpan.Zero),
            ActualArrival = raw.ActualArrOffset is { } arr ? new DateTimeOffset(baseUtc + arr, TimeSpan.Zero) : null,
            Terminal = raw.TerminalCode,
            Gate = raw.GateCode,
            DelayReason = raw.DelayReasonText,
            LastUpdatedUtc = new DateTimeOffset(baseUtc + raw.LastUpdatedOffset, TimeSpan.Zero)
        };

        return Task.FromResult<ProviderReading?>(reading);
    }

    // spec.md §3 — AeroTrack status mapping table.
    private static FlightStatusCode MapStatus(string statusCode) => statusCode switch
    {
        "ON_TIME" => FlightStatusCode.OnTime,
        "DELAYED" => FlightStatusCode.Delayed,
        "CANCELLED" => FlightStatusCode.Cancelled,
        "DIVERTED" => FlightStatusCode.Diverted,
        _ => FlightStatusCode.Unknown
    };
}
