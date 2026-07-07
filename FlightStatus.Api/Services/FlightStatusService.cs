using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;

namespace FlightStatus.Api.Services;

/// <summary>
/// Orchestrates calls to all registered <see cref="IFlightStatusProvider"/>s and applies
/// the provider selection logic from spec.md §4:
///   1. Both respond -> later LastUpdatedUtc wins (tie -> AeroTrack).
///   2. Exactly one responds -> use it.
///   3. Neither responds -> Unknown, Source = "None".
/// Provider exceptions are caught and logged here, then treated as "no reading" so a
/// single provider outage never surfaces as a 500 to the caller.
/// </summary>
public class FlightStatusService
{
    private readonly IEnumerable<IFlightStatusProvider> _providers;
    private readonly ILogger<FlightStatusService> _logger;

    public FlightStatusService(IEnumerable<IFlightStatusProvider> providers, ILogger<FlightStatusService> logger)
    {
        _providers = providers;
        _logger = logger;
    }

    public async Task<FlightStatusResult> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct)
    {
        var readings = new List<ProviderReading>();

        foreach (var provider in _providers)
        {
            try
            {
                var reading = await provider.GetStatusAsync(flightNumber, date, ct);
                if (reading is not null)
                {
                    readings.Add(reading);
                }
                else
                {
                    _logger.LogInformation(
                        "Provider {Provider} returned no data for flight {FlightNumber} on {Date}.",
                        provider.Name, flightNumber, date);
                }
            }
            catch (Exception ex)
            {
                // A provider outage must not take down the whole request — log and move on.
                _logger.LogWarning(ex,
                    "Provider {Provider} failed for flight {FlightNumber} on {Date}. Treating as no data.",
                    provider.Name, flightNumber, date);
            }
        }

        var chosen = SelectReading(readings);

        return chosen is null
            ? BuildUnknownResult(flightNumber, date)
            : BuildResult(flightNumber, date, chosen);
    }

    /// <summary>
    /// Picks the reading with the later LastUpdatedUtc. Ties prefer AeroTrack (richer data).
    /// Returns null if there are no readings at all.
    /// </summary>
    internal static ProviderReading? SelectReading(IReadOnlyList<ProviderReading> readings)
    {
        if (readings.Count == 0) return null;
        if (readings.Count == 1) return readings[0];

        return readings
            .OrderByDescending(r => r.LastUpdatedUtc)
            .ThenBy(r => r.SourceName == "AeroTrack" ? 0 : 1) // tie-break: AeroTrack first
            .First();
    }

    private static FlightStatusResult BuildResult(string flightNumber, DateOnly date, ProviderReading reading) =>
        new()
        {
            FlightNumber = flightNumber,
            Date = date.ToString("yyyy-MM-dd"),
            Status = reading.Status,
            Message = BuildMessage(flightNumber, reading.Status),
            ScheduledDeparture = reading.ScheduledDeparture,
            ActualDeparture = reading.ActualDeparture,
            ScheduledArrival = reading.ScheduledArrival,
            ActualArrival = reading.ActualArrival,
            Terminal = reading.Terminal,
            Gate = reading.Gate,
            DelayReason = reading.DelayReason,
            Source = reading.SourceName,
            LastUpdatedUtc = reading.LastUpdatedUtc
        };

    private static FlightStatusResult BuildUnknownResult(string flightNumber, DateOnly date) =>
        new()
        {
            FlightNumber = flightNumber,
            Date = date.ToString("yyyy-MM-dd"),
            Status = FlightStatusCode.Unknown,
            Message = "No status available for this flight from either provider.",
            Source = "None",
            LastUpdatedUtc = null
        };

    private static string BuildMessage(string flightNumber, FlightStatusCode status) => status switch
    {
        FlightStatusCode.OnTime => $"Flight {flightNumber} is on time.",
        FlightStatusCode.Delayed => $"Flight {flightNumber} is delayed.",
        FlightStatusCode.Cancelled => $"Flight {flightNumber} has been cancelled.",
        FlightStatusCode.Diverted => $"Flight {flightNumber} has been diverted.",
        _ => $"Flight {flightNumber} status is unknown."
    };
}
