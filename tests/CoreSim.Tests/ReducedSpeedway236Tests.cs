using SharedWorldSpeedway;
using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class ReducedSpeedway236Tests
{
    [Fact]
    public void PhysicalTrackWidthUsesThePhysicalKerbAsItsOrigin()
    {
        var frame = new TrackFrame(CoreSim.Analysis.MatchedVenueProfiles.CreateMotoarenaStandingStartTrack());
        var road = frame.RoadAt(5, 0);
        var outer = frame.RoadAt(5, frame.PhysicalWidthMeters(road) - TrackFrame.MeasurementLineFromInnerMeters);
        Assert.Equal(1, frame.PhysicalPosition(road).InnerMeters, 10);
        Assert.Equal(1, frame.PhysicalPosition(outer).Fraction, 10);
        var beyond = frame.PhysicalPosition(frame.RoadAt(5, -1.4));
        Assert.True(beyond.InnerMeters < 0);
        Assert.Equal(beyond.WidthMeters, beyond.InnerMeters + beyond.OuterMeters, 10);
        Assert.Equal(.50, RacingLineGeometry.SweptClearanceLowerBound(.72, .60, .20), 10);
    }

    [Fact]
    public void ReducedPlantPreservesDelayedActuationAndRepeatability()
    {
        var g = new Geometry215(new Geometry214(147, 70, .45, 26.4, 52.7, new(0, .21),
            new(.7, -.12), new(-.6, -.12), .33, .008, .7), Axes215.All);
        var plant = new ReducedPlant236(g, new(0, 0, .21), 0, new(1.40, 9.0, SteeringRate: 1.80));
        var s = new ReducedPlant236.State(1, new(0, 0), new(22, 0), 0, 0, 0, 0, 0,
            22 / .33, 22 / .33 * 9, new(0, 0, .21), default, 650, 0, 0, 0, default, 0);
        var active = new Command215(new(-.14f, .9f), new(.21, 0, 0));
        Activation215[] tape = [new(1, 1.05, active)];
        var unpowered = plant.Advance(s, tape, .020);
        Assert.Equal(default, unpowered.Before.Active);
        Assert.Equal(plant.Advance(s, [], .020), unpowered);
        var preActivation = s;
        while (preActivation.Time < 1.05 - 1e-10)
            preActivation = plant.Advance(preActivation, tape, .020).After;
        Assert.Equal(1.05, preActivation.Time, 10);
        var step = plant.Advance(preActivation, tape, .010);
        Assert.Equal(active, step.Before.Active);
        Assert.Equal(step, plant.Advance(preActivation, tape, .010));
        Assert.InRange(Math.Abs(step.After.Steer - step.Before.Steer), 0, .018 + 1e-12);
        Assert.True(step.Forces.TyreWatts >= 0);
        Assert.Equal(147 * LoadBasedTyreGrip.GravityMetersPerSecondSquared, step.Forces.FrontN + step.Forces.RearN, 8);
        Assert.InRange(step.Forces.RiderForce.Norm, 0, 700.00001);
        Assert.InRange(Math.Abs(step.Forces.RiderPower), 0, 350.00001);
    }
}
