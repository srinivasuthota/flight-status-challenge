using FlightStatus.Api.Models;

namespace FlightStatus.Api.Providers;

/// <summary>
/// Abstraction over a single flight data provider. Implementations own their own
/// raw response shape and status vocabulary internally, and are responsible for
/// mapping it into a <see cref="ProviderReading"/> before returning.
///
/// Returning null (rather than throwing) is the expected way to say "this provider
/// has no data for this flight/date" (spec.md §2). Implementations should still let
/// genuine failures (simulated outages) throw — the caller is responsible for
/// catching those, logging them, and treating them the same as "no data".
/// </summary>
public interface IFlightStatusProvider
{
    /// <summary>"AeroTrack" | "QuickFlight" — used for FlightStatusResult.Source and logging.</summary>
    string Name { get; }

    Task<ProviderReading?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct);
}
