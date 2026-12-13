using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class Dynamic243Tests
{
    [Fact]
    public void BriefUnloadingIsDistinctFromGrowingGapAndPitch()
    {
        Assert.Equal(0, Study191.AirRisk243(.02, .002, 0));
        double risk = Study191.AirRisk243(.1, .01, 0);
        Assert.True(risk > 0);
        Assert.True(Study191.AirRisk243(.15, .01, 0) > risk);
        Assert.True(Study191.AirRisk243(.1, .02, 0) > risk);
        Assert.True(Study191.AirRisk243(.1, .01, .5) > risk);
    }

    [Fact]
    public void CrossingSpeedThresholdDoesNotGuaranteeBalance()
    {
        Assert.True(Study191.Stable243(31, .3, -.2, -1, 200));
        Assert.False(Study191.Stable243(31, 1.5, -.2, -1, 200));
        Assert.False(Study191.Stable243(31, .3, -.9, -1, 200));
        Assert.False(Study191.Stable243(31, .3, -.2, -3.2, 200));
        Assert.False(Study191.Stable243(31, .3, -.2, -1, 0));
    }
}
