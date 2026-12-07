using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class GamePhysics233Tests
{
    [Fact]
    public void ReusedCurveClearanceHasTheOriginalBitsOnBothSidesAndAroundTrackJoins()
    {
        var frame = TrackGeometryAudit.Frame(TrackShapeVariant.All().Last());
        var edges = new RacingLineGeometry(frame);
        int checks = 0;
        for (int i = 0; i < 80; i++)
        {
            double station = frame.LapMeters * i / 80;
            foreach (double offset in new[] { -1.2, -.8, 6, 11.4, 15.8, 16.4 })
            {
                var (p, road) = frame.At(station, offset);
                var tip = p + .80f * road.Tangent;
                var capsules = new MechanicalCapsule[] { new(new(p.X, p.Y), new(tip.X, tip.Y), .12),
                    new(new(tip.X, tip.Y), new(p.X - .55 * road.Outward.X, p.Y - .55 * road.Outward.Y), .18),
                    new(new(tip.X, tip.Y), new(tip.X, tip.Y), .045) };
                Assert.Equal(BitConverter.DoubleToInt64Bits(edges.ProjectedClearance(capsules)),
                    BitConverter.DoubleToInt64Bits(edges.ProjectedClearance(capsules, reuseExact: true)));
                checks++;
            }
        }
        Assert.Equal(480, checks);
    }

    [Fact]
    public void EngagedClutchSkipsOneTrialWithoutChangingTheSolution()
    {
        var p = RearWheelParameters.Default;
        var shaft = new CrankClutch144(LaunchParameters144.Default, 750, new());
        foreach (double drive in new[] { 0d, .35, 1 })
        {
            var evaluate = shaft.EngineMidpointEvaluator64(drive, .0025);
            var a = shaft.Evaluate64(drive, 8, .94, .0025, true, Wheel, evaluate);
            var b = shaft.Evaluate64(drive, 8, .94, .0025, true, Wheel, evaluate, skipUnusedTrial: true);
            Assert.Equal(a with { WheelQueries = a.WheelQueries - 1 }, b);
        }
        RearWheelTrial64 Wheel(double torque) =>
            RearWheelDynamics.EvaluateCombined64(24, .4, 86, 147, 850, torque, 0, .0025, p);
    }
}
