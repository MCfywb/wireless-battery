using BatteryMonitor.Core;
using BatteryMonitor.Providers;
using Xunit;

namespace BatteryMonitor.Tests;

public class PercentParserTests
{
    [Fact]
    public void ByteValueIsKept()
    {
        Assert.Equal(88, PercentParser.From((byte)88));
    }

    [Fact]
    public void ZeroStaysZero()
    {
        Assert.Equal(0, PercentParser.From((byte)0));
    }

    [Fact]
    public void HundredIsValid()
    {
        Assert.Equal(100, PercentParser.From(100u));
    }

    [Fact]
    public void SentinelValueIsRejected()
    {
        Assert.Null(PercentParser.From((byte)255));
    }

    [Fact]
    public void AboveHundredIsRejected()
    {
        Assert.Null(PercentParser.From(101L));
    }

    [Fact]
    public void NegativeIsRejected()
    {
        Assert.Null(PercentParser.From(-1));
    }

    [Fact]
    public void NullIsNull()
    {
        Assert.Null(PercentParser.From(null));
    }

    [Fact]
    public void StringIsNotParsed()
    {
        Assert.Null(PercentParser.From("88"));
    }
}

public class DeviceKindGuesserTests
{
    [Theory]
    [InlineData("vivo TWS 3i", DeviceKind.Headphones)]
    [InlineData("iQOO TWS 2", DeviceKind.Headphones)]
    [InlineData("Keychron K3 Keyboard", DeviceKind.Keyboard)]
    [InlineData("Logitech Mouse", DeviceKind.Mouse)]
    public void KnownKeywordsMapToKind(string name, DeviceKind expected)
    {
        Assert.Equal(expected, DeviceKindGuesser.From(name));
    }

    [Theory]
    [InlineData("VALKYRIE M1")]
    [InlineData("")]
    [InlineData(null)]
    public void UnknownNamesStayUnknown(string? name)
    {
        Assert.Equal(DeviceKind.Unknown, DeviceKindGuesser.From(name));
    }
}
