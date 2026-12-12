using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class Recovery242Tests
{
    [Fact]
    public void RiskFollowsTransportTowardEitherBoundary()
    {
        double inward = Study191.Pressure242(-2, 3.5, 9, 3);
        Assert.True(inward > 0);
        Assert.Equal(inward, Study191.Pressure242(2, 9, 3.5, 3));
        Assert.Equal(0, Study191.Pressure242(2, 3.5, 9, 3));
        Assert.Equal(0, Study191.Pressure242(0, 1, 1, 3));
        Assert.True(inward > Study191.Pressure242(-2, 3.5, 9, 10));
    }

    [Fact]
    public void BlendIsMonotonicAndDoesNotJumpAtFourMetersPerSecond()
    {
        foreach (double outward in new[] { -3, 0, 3 })
        {
            double previous = 0;
            for (int step = 0; step <= 500; step++)
            {
                double next = Study191.Blend242(.01 * step, outward, .7);
                Assert.InRange(next - previous, 0, .02);
                previous = next;
            }
            Assert.Equal(1, previous);
        }
        Assert.Equal(.5, Study191.Blend242(4, 0, .7), 12);
    }
}
