using SharedWorldSpeedway;
using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class ReducedRoll237Tests
{
    [Theory]
    [InlineData(.21, -.18, -.74, -1.3, .41, 1.05)]
    [InlineData(-2.70, .31, .54, .7, -.52, .45)]
    public void RollPitchAndYawRateRoundTripThroughTheRepositoryOrientation(
        double yaw, double pitch, double roll, double dr, double dp, double dy)
    {
        var pose = Attitude215.Pose(yaw, pitch, roll);
        var rates = new RollDynamics237.Rates(dr, dp, dy);
        var omega = RollDynamics237.ToWorld(yaw, pitch, rates);
        var recovered = RollDynamics237.FromWorld(yaw, pitch, omega);
        Assert.Equal(dr, recovered.Roll, 12);
        Assert.Equal(dp, recovered.Pitch, 12);
        Assert.Equal(dy, recovered.Yaw, 12);
        const double dt = 1e-7;
        var stepped = Attitude215.Pose(yaw + dy * dt, pitch + dp * dt, roll + dr * dt);
        var initial = pose.Apply(Vec215.Forward);
        var derivative = (stepped.Apply(Vec215.Forward) - initial) / dt;
        Assert.InRange((derivative - omega.Cross(initial)).Norm, 0, 3e-7);
        Assert.True(Math.Abs(omega.Z - dy) > .05);
    }

    [Fact]
    public void CorrectedMappingReproducesBothContactPatchVelocitiesBeforeTheFirstStep()
    {
        var g = Geometry();
        var rider = new Vec215(.05, .02, .189);
        var pose = Attitude215.Pose(1.11, .13, -.65);
        var s = new State215(1, new(3, 5, .52), new(1200, 2300, -20), pose, default,
            rider, default, 6, 70, .03, default);
        s = g.WithRates(s, new(.4, -.31, .53), new(.08, -.04, .015));
        var original = g.Motion(s);
        var plant = new ReducedPlant236(g, new(0, 0, .21), 0, new(1.40, 9.0), new("R1"));
        var patched = plant.ContactSnapshot(plant.Map(g, s, null));
        var front = g.Contact(s, original, true, 0);
        var rear = g.Contact(s, original, false, 0);
        Assert.InRange((patched.Front.Velocity - front.Velocity).Norm, 0, 1e-10);
        Assert.InRange((patched.Rear.Velocity - rear.Velocity).Norm, 0, 1e-10);
        Assert.Equal(front.Gap, patched.Front.Gap, 12);
        Assert.Equal(rear.Gap, patched.Rear.Gap, 12);
    }

    [Fact]
    public void RotationalMassMatrixClosesBothProjectedEquations()
    {
        var g = Geometry();
        var pose = Attitude215.Pose(.3, .18, -.58);
        var s = new State215(1, default, default, pose, default,
            new(.05, .07, .19), default, 0, 0, 0, default);
        var moment = new Vec215(2, 5, -12);
        var q = RollDynamics237.Coupled(g, s, default, 0, 0, 0, 0, 0, 0, 0, 0, default, moment, 0);
        Assert.True(q.RollInertia * q.YawInertia - q.CrossInertia * q.CrossInertia > 0);
        Assert.True(Math.Abs(q.CrossInertia) > .1);
        Assert.Equal(moment.Dot(pose.Apply(Vec215.Forward)), q.RollInertia * q.RollAcceleration + q.CrossInertia * q.YawAcceleration, 11);
        Assert.Equal(moment.Z, q.CrossInertia * q.RollAcceleration + q.YawInertia * q.YawAcceleration, 11);
    }

    private static Geometry215 Geometry() => new(new Geometry214(147, 70, .45, 26.4, 52.7, new(0, .21),
        new(.7, -.12), new(-.6, -.12), .33, .008, .7), Axes215.All);
}
