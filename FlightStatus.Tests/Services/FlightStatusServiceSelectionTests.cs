using FlightStatus.Api.Models;
using FlightStatus.Api.Services;
using Xunit;

namespace FlightStatus.Tests.Services;

/// <summary>
/// Directly exercises FlightStatusService.SelectReading (internal, exposed via
/// InternalsVisibleTo) with hand-built ProviderReading fixtures. This isolates the
/// selection rule from spec.md §4 from provider stubs / HTTP, so failures point
/// straight at the selection logic itself.
/// </summary>
public class FlightStatusServiceSelectionTests
{
    private static ProviderReading Reading(string source, FlightStatusCode status, DateTimeOffset lastUpdated) =>
        new()
        {
            SourceName = source,
            Status = status,
            LastUpdatedUtc = lastUpdated
        };

    [Fact]
    public void SelectReading_NoReadings_ReturnsNull()
    {
        var result = FlightStatusService.SelectReading(new List<ProviderReading>());

        Assert.Null(result);
    }

    [Fact]
    public void SelectReading_OnlyAeroTrackResponds_ReturnsAeroTrack()
    {
        var aeroTrack = Reading("AeroTrack", FlightStatusCode.Cancelled, DateTimeOffset.UtcNow);

        var result = FlightStatusService.SelectReading(new List<ProviderReading> { aeroTrack });

        Assert.Same(aeroTrack, result);
    }

    [Fact]
    public void SelectReading_OnlyQuickFlightResponds_ReturnsQuickFlight()
    {
        var quickFlight = Reading("QuickFlight", FlightStatusCode.OnTime, DateTimeOffset.UtcNow);

        var result = FlightStatusService.SelectReading(new List<ProviderReading> { quickFlight });

        Assert.Same(quickFlight, result);
    }

    [Fact]
    public void SelectReading_BothRespond_PicksLaterLastUpdatedUtc()
    {
        var older = Reading("QuickFlight", FlightStatusCode.OnTime, DateTimeOffset.UtcNow.AddMinutes(-10));
        var newer = Reading("AeroTrack", FlightStatusCode.Delayed, DateTimeOffset.UtcNow);

        var result = FlightStatusService.SelectReading(new List<ProviderReading> { older, newer });

        Assert.Same(newer, result);
    }

    [Fact]
    public void SelectReading_BothRespond_LaterQuickFlightBeatsOlderAeroTrack()
    {
        // Selection is purely timestamp-driven — it must not hardcode a provider preference
        // except as an explicit tie-break (see next test).
        var olderAeroTrack = Reading("AeroTrack", FlightStatusCode.Delayed, DateTimeOffset.UtcNow.AddMinutes(-10));
        var newerQuickFlight = Reading("QuickFlight", FlightStatusCode.OnTime, DateTimeOffset.UtcNow);

        var result = FlightStatusService.SelectReading(new List<ProviderReading> { olderAeroTrack, newerQuickFlight });

        Assert.Same(newerQuickFlight, result);
    }

    [Fact]
    public void SelectReading_TiedTimestamps_PrefersAeroTrack()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var quickFlight = Reading("QuickFlight", FlightStatusCode.OnTime, timestamp);
        var aeroTrack = Reading("AeroTrack", FlightStatusCode.Delayed, timestamp);

        var result = FlightStatusService.SelectReading(new List<ProviderReading> { quickFlight, aeroTrack });

        Assert.Same(aeroTrack, result);
    }
}
