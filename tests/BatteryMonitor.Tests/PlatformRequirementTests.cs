using BatteryMonitor.Core;
using Xunit;

namespace BatteryMonitor.Tests;

public class PlatformRequirementTests
{
    [Theory]
    [InlineData(26100)]
    [InlineData(26101)]
    [InlineData(26300)]
    public void BuildsAtOrAboveFloorAreSupported(int build)
    {
        Assert.True(PlatformRequirement.IsSupported(build));
    }

    [Theory]
    [InlineData(26100 - 1)]
    [InlineData(22631)]
    [InlineData(19045)]
    [InlineData(7601)]
    public void BuildsBelowFloorAreRejected(int build)
    {
        Assert.False(PlatformRequirement.IsSupported(build));
    }

    [Fact]
    public void RequirementMatchesWindows11Build26100()
    {
        Assert.Equal(10, PlatformRequirement.Major);
        Assert.Equal(0, PlatformRequirement.Minor);
        Assert.Equal(26100, PlatformRequirement.Build);
    }
}
