using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;
using Xunit;

namespace FlightStatus.Tests.Providers;

public class AeroTrackProviderTests
{
    private readonly AeroTrackProvider _sut = new();
    private static readonly DateOnly TestDate = new(2026, 7, 7);

    [Theory]
    [InlineData("AT101", FlightStatusCode.Delayed)]
    [InlineData("AT303", FlightStatusCode.Cancelled)]
    [InlineData("DV404", FlightStatusCode.Diverted)]
    public async Task GetStatusAsync_KnownFlight_MapsToCorrectUnifiedStatus(string flightNumber, FlightStatusCode expected)
    {
        var reading = await _sut.GetStatusAsync(flightNumber, TestDate, CancellationToken.None);

        Assert.NotNull(reading);
        Assert.Equal(expected, reading!.Status);
        Assert.Equal("AeroTrack", reading.SourceName);
    }

    [Fact]
    public async Task GetStatusAsync_UnknownFlight_ReturnsNull()
    {
        var reading = await _sut.GetStatusAsync("QF202", TestDate, CancellationToken.None);

        Assert.Null(reading);
    }

    [Fact]
    public async Task GetStatusAsync_FlightNumberIsCaseInsensitive()
    {
        var lower = await _sut.GetStatusAsync("at101", TestDate, CancellationToken.None);
        var upper = await _sut.GetStatusAsync("AT101", TestDate, CancellationToken.None);

        Assert.NotNull(lower);
        Assert.NotNull(upper);
        Assert.Equal(upper!.Status, lower!.Status);
    }

    [Fact]
    public async Task GetStatusAsync_SimulatedOutageFlight_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetStatusAsync("ER500", TestDate, CancellationToken.None));
    }

    [Fact]
    public async Task GetStatusAsync_DelayedFlight_IncludesAeroTrackOnlyFields()
    {
        var reading = await _sut.GetStatusAsync("AT101", TestDate, CancellationToken.None);

        Assert.NotNull(reading);
        Assert.Equal("3", reading!.Terminal);
        Assert.Equal("B12", reading.Gate);
        Assert.Equal("Air traffic control", reading.DelayReason);
    }

    [Fact]
    public async Task GetStatusAsync_CancelledFlight_HasNoActualTimes()
    {
        var reading = await _sut.GetStatusAsync("AT303", TestDate, CancellationToken.None);

        Assert.NotNull(reading);
        Assert.Null(reading!.ActualDeparture);
        Assert.Null(reading.ActualArrival);
    }
}
