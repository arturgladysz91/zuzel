using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;
using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class ReducedQualification238Tests
{
    [Fact]
    public void SharedSignedQueryPreservesBothAuthoritativeClearances()
    {
        var shaped = TrackGeometryAudit.Frame(TrackShapeVariant.All().Last());
        var original = new TrackFrame(CoreSim.Analysis.MatchedVenueProfiles.CreateMotoarenaStandingStartTrack());
        foreach (var frame in new[] { shaped, original })
        {
            var edges = new RacingLineGeometry(frame);
            for (int i = 0; i < 80; i++)
            foreach (double offset in new[] { -1.3, -.75, 4, 10.7, 15.4, 17.1 })
            {
                var (center, road) = frame.At(frame.LapMeters * i / 80, 0);
                var p = center + (float)offset * road.Outward;
                var tip = p + .80f * road.Tangent;
                MechanicalCapsule[] capsules = [new(new(p.X, p.Y), new(tip.X, tip.Y), .12),
                    new(new(tip.X, tip.Y), new(p.X - .55 * road.Outward.X, p.Y - .55 * road.Outward.Y), .18)];
                var fast = edges.ProjectedClearancePair(capsules);
                Assert.Equal(BitConverter.DoubleToInt64Bits(edges.ProjectedClearance(capsules, reuseExact: true)),
                    BitConverter.DoubleToInt64Bits(fast.Boundary));
                Assert.Equal(BitConverter.DoubleToInt64Bits(edges.ProjectedOuterClearance(capsules)),
                    BitConverter.DoubleToInt64Bits(fast.Outer));
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void GeometricSupportUsesNoForceFromAirborneWheelsAndBoot(int load)
    {
        var g = new Geometry215(new Geometry214(147, 70, .45, 26.4, 52.7, new(0, .21),
            new(.7, -.12), new(-.6, -.12), .33, .008, .7), Axes215.All);
        var variant = new ReducedPlant236.Variant237("test", Coupled: true, Boot: true, Diagnostics238: true,
            Load: (ReducedPlant236.LoadResponse238)load);
        var plant = new ReducedPlant236(g, new(0, 0, .21), 0, new(1.40, 9.0, SoilShare: .12), variant);
        var root = new State215(1, new(0, 0, 1.2), new(3200, 60, 0), Attitude215.Pose(0, .03, -.3), default,
            new(0, 0, .21), default, 6, 70, .03, default);
        var initial = plant.Map(g, root, null);
        var probe = plant.Probe238(initial);
        Assert.True(probe.Rotation!.FrontGap > 0 && probe.Rotation.RearGap > 0 && probe.Rotation.BootGap > 0);
        Assert.Equal(0, probe.FrontN);
        Assert.Equal(0, probe.RearN);
        Assert.Equal(0, probe.FyFront);
        Assert.Equal(0, probe.FxRear);
        Assert.Equal(default, probe.Details238!.BootForce);
        Assert.Equal(0, probe.SoilWatts);
    }
}
