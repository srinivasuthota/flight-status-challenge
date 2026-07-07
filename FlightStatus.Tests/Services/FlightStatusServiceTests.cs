using FlightStatus.Api.Models;
using FlightStatus.Api.Providers;
using FlightStatus.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FlightStatus.Tests.Services;

/// <summary>
/// Minimal test double standing in for a real provider, so these tests can force
/// every combination (both respond / one responds / neither responds / one throws)
/// without depending on the specific AeroTrack/QuickFlight fixture data.
/// </summary>
internal class FakeProvider : IFlightStatusProvider
{
    private readonly ProviderReading? _reading;
    private readonly Exception? _throws;

    public string Name { get; }

    public FakeProvider(string name, ProviderReading? reading) { Name = name; _reading = reading; }
    public FakeProvider(string name, Exception throws) { Name = name; _throws = throws; }

    public Task<ProviderReading?> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct)
    {
        if (_throws is not null) throw _throws;
        return Task.FromResult(_reading);
    }
}

public class FlightStatusServiceTests
{
    private static readonly DateOnly TestDate = new(2026, 7, 7);

    private static ProviderReading Reading(string source, FlightStatusCode status, DateTimeOffset lastUpdated) =>
        new() { SourceName = source, Status = status, LastUpdatedUtc = lastUpdated };

    private static FlightStatusService BuildService(params IFlightStatusProvider[] providers) =>
        new(providers, NullLogger<FlightStatusService>.Instance);

    [Fact]
    public async Task GetStatusAsync_BothProvidersRespond_UsesLaterTimestamp()
    {
        var aeroTrack = new FakeProvider("AeroTrack", Reading("AeroTrack", FlightStatusCode.Delayed, DateTimeOffset.UtcNow));
        var quickFlight = new FakeProvider("QuickFlight", Reading("QuickFlight", FlightStatusCode.OnTime, DateTimeOffset.UtcNow.AddMinutes(-30)));

        var result = await BuildService(aeroTrack, quickFlight).GetStatusAsync("AT101", TestDate, CancellationToken.None);

        Assert.Equal(FlightStatusCode.Delayed, result.Status);
        Assert.Equal("AeroTrack", result.Source);
    }

    [Fact]
    public async Task GetStatusAsync_OnlyAeroTrackResponds_UsesAeroTrack()
    {
        var aeroTrack = new FakeProvider("AeroTrack", Reading("AeroTrack", FlightStatusCode.Cancelled, DateTimeOffset.UtcNow));
        var quickFlight = new FakeProvider("QuickFlight", (ProviderReading?)null);

        var result = await BuildService(aeroTrack, quickFlight).GetStatusAsync("AT303", TestDate, CancellationToken.None);

        Assert.Equal(FlightStatusCode.Cancelled, result.Status);
        Assert.Equal("AeroTrack", result.Source);
    }

    [Fact]
    public async Task GetStatusAsync_OnlyQuickFlightResponds_UsesQuickFlight()
    {
        var aeroTrack = new FakeProvider("AeroTrack", (ProviderReading?)null);
        var quickFlight = new FakeProvider("QuickFlight", Reading("QuickFlight", FlightStatusCode.OnTime, DateTimeOffset.UtcNow));

        var result = await BuildService(aeroTrack, quickFlight).GetStatusAsync("QF202", TestDate, CancellationToken.None);

        Assert.Equal(FlightStatusCode.OnTime, result.Status);
        Assert.Equal("QuickFlight", result.Source);
    }

    [Fact]
    public async Task GetStatusAsync_NeitherProviderResponds_ReturnsUnknownWithMessage()
    {
        var aeroTrack = new FakeProvider("AeroTrack", (ProviderReading?)null);
        var quickFlight = new FakeProvider("QuickFlight", (ProviderReading?)null);

        var result = await BuildService(aeroTrack, quickFlight).GetStatusAsync("ZZ999", TestDate, CancellationToken.None);

        Assert.Equal(FlightStatusCode.Unknown, result.Status);
        Assert.Equal("None", result.Source);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
        Assert.Null(result.LastUpdatedUtc);
    }

    [Fact]
    public async Task GetStatusAsync_OneProviderThrows_OtherStillUsed_NoExceptionSurfaces()
    {
        var aeroTrack = new FakeProvider("AeroTrack", new InvalidOperationException("simulated outage"));
        var quickFlight = new FakeProvider("QuickFlight", Reading("QuickFlight", FlightStatusCode.OnTime, DateTimeOffset.UtcNow));

        var result = await BuildService(aeroTrack, quickFlight).GetStatusAsync("ER500", TestDate, CancellationToken.None);

        Assert.Equal(FlightStatusCode.OnTime, result.Status);
        Assert.Equal("QuickFlight", result.Source);
    }

    [Fact]
    public async Task GetStatusAsync_BothProvidersThrow_ReturnsUnknown_DoesNotPropagate()
    {
        var aeroTrack = new FakeProvider("AeroTrack", new InvalidOperationException("simulated outage 1"));
        var quickFlight = new FakeProvider("QuickFlight", new InvalidOperationException("simulated outage 2"));

        var result = await BuildService(aeroTrack, quickFlight).GetStatusAsync("ZZ999", TestDate, CancellationToken.None);

        Assert.Equal(FlightStatusCode.Unknown, result.Status);
        Assert.Equal("None", result.Source);
    }

    [Theory]
    [InlineData(FlightStatusCode.OnTime, "on time")]
    [InlineData(FlightStatusCode.Delayed, "delayed")]
    [InlineData(FlightStatusCode.Cancelled, "cancelled")]
    [InlineData(FlightStatusCode.Diverted, "diverted")]
    public async Task GetStatusAsync_Message_ReflectsStatus(FlightStatusCode status, string expectedFragment)
    {
        var provider = new FakeProvider("AeroTrack", Reading("AeroTrack", status, DateTimeOffset.UtcNow));
        var other = new FakeProvider("QuickFlight", (ProviderReading?)null);

        var result = await BuildService(provider, other).GetStatusAsync("TEST1", TestDate, CancellationToken.None);

        Assert.Contains(expectedFragment, result.Message, StringComparison.OrdinalIgnoreCase);
    }
}
