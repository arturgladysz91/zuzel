using SpeedwayHandling;
using SharedWorldSpeedway;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class GamePhysics232Tests
{
    [Theory]
    [InlineData(-40, -3)]
    [InlineData(12, -2)]
    [InlineData(-12, 2)]
    [InlineData(0, 0)]
    [InlineData(12, 2)]
    [InlineData(40, 3)]
    public void DirectShearStaysPassiveAndWithinTheContactBudget(double forwardSlip, double sideSlip)
    {
        const double capacity = 650;
        var (forward, side) = GamePhysics232.Tyre(capacity, forwardSlip, sideSlip, 4);
        Assert.True(forward * forwardSlip - side * sideSlip >= 0);
        Assert.True(Math.Sqrt(forward * forward + side * side) <= capacity);
        if (forwardSlip == 0) Assert.Equal(0, forward);
    }

    [Theory]
    [InlineData(-12)]
    [InlineData(0)]
    [InlineData(12)]
    public void SoilDisplacementReservesContactCapacityAndNeedsLoadedSideMotion(double lateral)
    {
        const double normal = 660;
        const double fraction = .12;
        double result = GamePhysics232.SoilShare(normal, lateral, 2.8, fraction);
        Assert.InRange(result, 0, normal * fraction);
        Assert.Equal(0, GamePhysics232.SoilShare(0, lateral, 2.8, fraction));
        if (lateral == 0) Assert.Equal(0, result);
        else Assert.Equal(result, GamePhysics232.SoilShare(normal, -lateral, 2.8, fraction));
    }

    [Fact]
    public void ReusedCrankWorkspaceMatchesEachNewPhysicalTrial()
    {
        var work = new CrankClutch144.MidpointWorkspace64();
        var shaft = new CrankClutch144(lossH26: new EngineLossH26());
        foreach (double rpm in new[] { 2500d, 5200, 8500, 11000, 11950 })
        foreach (double drive in new[] { 0d, .35, 1 })
        foreach (double dt in new[] { .000625, .0025, .005 })
        {
            double omega = rpm * Math.PI / 30;
            var reference = new CrankClutch144(shaft.Parameters, omega, shaft.LossH26).EngineMidpointEvaluator64(drive, dt);
            var candidate = work.Prepare(shaft, omega, drive, dt);
            foreach (double torque in new[] { -30d, 0, 32, 75 })
                Assert.Equal(BitConverter.DoubleToInt64Bits(reference(torque)), BitConverter.DoubleToInt64Bits(candidate(torque)));
        }
    }
}
