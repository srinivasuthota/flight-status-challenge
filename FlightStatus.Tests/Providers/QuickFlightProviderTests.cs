using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;
using Xunit;

namespace FlightStatus.Tests.Providers;

public class QuickFlightProviderTests
{
    private readonly QuickFlightProvider _sut = new();
    private static readonly DateOnly TestDate = new(2026, 7, 7);

    [Theory]
    [InlineData("QF202", FlightStatusCode.OnTime)]
    [InlineData("AT101", FlightStatusCode.OnTime)]
    public async Task GetStatusAsync_KnownFlight_MapsToCorrectUnifiedStatus(string flightNumber, FlightStatusCode expected)
    {
        var reading = await _sut.GetStatusAsync(flightNumber, TestDate, CancellationToken.None);

        Assert.NotNull(reading);
        Assert.Equal(expected, reading!.Status);
        Assert.Equal("QuickFlight", reading.SourceName);
    }

    [Fact]
    public async Task GetStatusAsync_DivertedInAeroTrack_MapsToDelayed_NotDiverted()
    {
        // DV404 is AeroTrack's "diverted" fixture; QuickFlight only knows LATE for it,
        // proving QuickFlight has no concept of Diverted and doesn't infer it.
        var reading = await _sut.GetStatusAsync("DV404", TestDate, CancellationToken.None);

        Assert.NotNull(reading);
        Assert.Equal(FlightStatusCode.Delayed, reading!.Status);
    }

    [Fact]
    public async Task GetStatusAsync_UnknownFlight_ReturnsNull()
    {
        var reading = await _sut.GetStatusAsync("AT303", TestDate, CancellationToken.None);

        Assert.Null(reading);
    }

    [Fact]
    public async Task GetStatusAsync_NeverIncludesAeroTrackOnlyFields()
    {
        var reading = await _sut.GetStatusAsync("QF202", TestDate, CancellationToken.None);

        Assert.NotNull(reading);
        Assert.Null(reading!.Terminal);
        Assert.Null(reading.Gate);
        Assert.Null(reading.DelayReason);
        Assert.Null(reading.ActualDeparture);
        Assert.Null(reading.ActualArrival);
    }
}
