using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class MinimalGame241Tests
{
    [Fact]
    public void EffectiveStrokeIsLimitedAndYieldsUnderLoad()
    {
        foreach (double q in new[] { 0, .001, .5, .999, 1 })
            foreach (double dt in new[] { .005, .01, .02 })
                foreach (double request in new[] { 0, .5, 1 })
                {
                    const double jac = .6;
                    double free = ReducedPlant236.Stroke241(q, request, 0, jac, dt);
                    double loaded = ReducedPlant236.Stroke241(q, request, -500, jac, dt);
                    Assert.True(loaded <= free);
                    foreach (double rate in new[] { free, loaded })
                    {
                        Assert.InRange(q + dt * rate, -1e-12, 1 + 1e-12);
                        Assert.InRange(Math.Abs(jac * rate), 0, 1.000000001);
                    }
                }
    }

    [Fact]
    public void LoadedShoeIsDissipativeAndSeparatesWithoutResidualForce()
    {
        var leg = new Leg216();
        foreach (double speed in new[] { -20.0, 0, 20 })
            foreach (double gap in new[] { -.004, 0, .01 })
            {
                var v = new Vec215(speed, -speed * .2, 0);
                var f = CompliantContact216.Evaluate(gap, Vec215.Up, v, leg.GroundStiffness, leg.GroundDamping, leg.GroundFriction);
                Assert.True(f.Force.Dot(v) <= 0);
                Assert.True(f.Force.Plane.Norm <= leg.GroundFriction * f.Force.Z + 1e-10);
                if (gap >= 0) Assert.Equal(default, f.Force);
                if (speed == 0) Assert.Equal(0, f.Force.Plane.Norm);
            }
    }
}
