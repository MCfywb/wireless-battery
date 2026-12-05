using BatteryMonitor.Core;
using Xunit;

namespace BatteryMonitor.Tests;

public class ReadingMergerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 2, 0, 0, TimeSpan.FromHours(8));
    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(3);

    private static DeviceReading Reading(
        string id = "dev-1",
        string name = "Device",
        int? percent = 50,
        string source = "pnp",
        bool isConnected = true,
        DateTimeOffset? observedAt = null,
        bool? isCharging = false,
        DeviceKind kind = DeviceKind.Mouse) =>
        new(id, name, percent, isCharging, observedAt ?? Now, source, isConnected, kind);

    [Fact]
    public void UnknownPercentStaysNullAndIsNotZero()
    {
        var state = Assert.Single(ReadingMerger.Merge([Reading(percent: null)], Now, StaleAfter));

        Assert.Null(state.Percent);
    }

    [Fact]
    public void RealZeroPercentIsKeptAsZero()
    {
        var state = Assert.Single(ReadingMerger.Merge([Reading(percent: 0)], Now, StaleAfter));

        Assert.Equal(0, state.Percent);
    }

    [Fact]
    public void HigherPrioritySourceWins()
    {
        var readings = new[]
        {
            Reading(percent: 40, source: "pnp"),
            Reading(percent: 55, source: "hid"),
        };

        var state = Assert.Single(ReadingMerger.Merge(readings, Now, StaleAfter));

        Assert.Equal(55, state.Percent);
        Assert.Equal("hid", state.Source);
    }

    [Fact]
    public void FallsBackToLowerPriorityWhenHigherHasNoValue()
    {
        var readings = new[]
        {
            Reading(percent: null, source: "hid"),
            Reading(percent: 40, source: "pnp"),
        };

        var state = Assert.Single(ReadingMerger.Merge(readings, Now, StaleAfter));

        Assert.Equal(40, state.Percent);
        Assert.Equal("pnp", state.Source);
    }

    [Fact]
    public void SameDeviceFromTwoSourcesCollapsesToOneRow()
    {
        var readings = new[]
        {
            Reading(id: "dev-1", source: "pnp"),
            Reading(id: "dev-1", source: "gatt"),
            Reading(id: "dev-2", name: "Other", source: "pnp"),
        };

        var states = ReadingMerger.Merge(readings, Now, StaleAfter);

        Assert.Equal(2, states.Count);
    }

    [Fact]
    public void StaleReadingIsFlaggedButValueIsNotCleared()
    {
        var state = Assert.Single(ReadingMerger.Merge(
            [Reading(percent: 45, observedAt: Now.AddMinutes(-10))],
            Now,
            StaleAfter));

        Assert.True(state.IsStale);
        Assert.Equal(45, state.Percent);
    }

    [Fact]
    public void FreshReadingIsNotStale()
    {
        var state = Assert.Single(ReadingMerger.Merge(
            [Reading(observedAt: Now.AddMinutes(-2))],
            Now,
            StaleAfter));

        Assert.False(state.IsStale);
    }

    [Fact]
    public void DisconnectedReadingKeepsDataButReportsNotConnected()
    {
        var state = Assert.Single(ReadingMerger.Merge(
            [Reading(percent: 80, isConnected: false)],
            Now,
            StaleAfter));

        Assert.False(state.IsConnected);
        Assert.Equal(80, state.Percent);
    }

    [Fact]
    public void StatesAreSortedByName()
    {
        var readings = new[]
        {
            Reading(id: "b", name: "Zeta"),
            Reading(id: "a", name: "Alpha"),
        };

        var states = ReadingMerger.Merge(readings, Now, StaleAfter);

        Assert.Equal("Alpha", states[0].Name);
        Assert.Equal("Zeta", states[1].Name);
    }
}
