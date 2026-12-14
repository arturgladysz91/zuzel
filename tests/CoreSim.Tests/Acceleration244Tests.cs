using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;
using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard","core")]
public sealed class Acceleration244Tests
{
    [Fact]
    public void StripProjectsBothCapsuleEndsAndRetainsSignedOutside()
    {
        var strip = new Strip244(new(8,3),0,12,6);
        Assert.Equal(40,strip.Project(new(48,3)).ReferenceMeters);
        Assert.Equal(5,strip.Position(strip.Project(new(48,4))).InnerMeters);
        MechanicalCapsule[] parts = [new(new(8,9),new(9,1),.2)];
        var (inside,outside) = strip.Clearance(parts);
        Assert.Equal(-.2-RacingLineGeometry.NumericalAllowanceMeters,inside,10);
        Assert.Equal(3.8-RacingLineGeometry.NumericalAllowanceMeters,outside,10);
    }

    [Fact]
    public void GrowingPitchAndRollCostMoreThanNormalUnloading()
    {
        double low = Study191.Risk244(.04,1050,0,0,0,.1);
        double brief = Study191.Risk244(0,1200,.03,.002,0,.1);
        double lift = Study191.Risk244(0,1200,.13,.010,.12,.1);
        Assert.True(low < brief && brief < lift);
        Assert.True(Study191.Risk244(0,0,.03,.002,0,.1)>brief);
        Assert.True(Study191.Risk244(.04,1050,0,0,0,1.3)>low);
    }

    [Fact]
    public void SlipSaturatesAndSideDemandCompetesForCapacity()
    {
        double Fx(double slip,double side) => GamePhysics232.Tyre(1500,slip,side,5).Longitudinal;
        Assert.True(Fx(5,0)<Fx(10,0) && Fx(10,0)<Fx(15,0));
        Assert.True(Fx(15,0)-Fx(10,0)<Fx(10,0)-Fx(5,0));
        Assert.True(Fx(10,1)<Fx(10,0));
        Assert.True(Fx(1000,0)<1500);
    }
}
