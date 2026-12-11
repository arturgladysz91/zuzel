using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class SustainableCorner239Tests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThreeAxisSolveClosesProjectedMomentumBalance(bool freeRider)
    {
        var g = Geometry();
        var euler = new RollDynamics237.Rates(.83, -.31, .48);
        var pose = Attitude215.Pose(.39, .13, -.64);
        var omega = RollDynamics237.ToWorld(pose.Yaw, pose.Pitch, euler);
        var shell = new State215(1, default, default, pose, default,
            new(.061, .085, .182), default, 0, 0, 0, default);
        var kinematics = new Kinematics215(pose.Body(omega), omega, new(.08, -.04, .01), default, 0);
        var response = Balance239.Solve(g, shell, kinematics, euler, 58, 510, -1.7, -11.2,
            new(12, -14, 11), new(110, 125, -150), 1.8, 13, freeRider);
        Assert.True(response.Acceleration.Norm > 1);
        Assert.InRange(response.AngularResidual.Norm, 0, 1e-10);
        if (!freeRider) return;
        var alpha = pose.Body(RollDynamics237.ToWorld(pose.Yaw, pose.Pitch,
            new(response.Acceleration.X, response.Acceleration.Y, response.Acceleration.Z)) +
            omega.Cross(pose.Apply(Vec215.Forward)) * euler.Roll +
            Vec215.Up.Cross(new(Math.Sin(pose.Yaw), -Math.Cos(pose.Yaw), 0)) * (euler.Yaw * euler.Pitch));
        var independent = (response.RiderAcceleration + alpha.Cross(shell.Rider) +
            kinematics.BodyRate.Cross(kinematics.RiderRate)) * g.Base.ReducedMass;
        Assert.InRange((response.RiderMomentumDerivative - independent).Norm, 0, 1e-10);
    }

    [Fact]
    public void HardPartCertificateBoundsDenseBottomAndIgnoresYawAndBootStroke()
    {
        var g = Geometry();
        var shape = new SpatialBike36();
        var plant = new ReducedPlant236(g, new(0, 0, .21), 0, new(1.40, 9.0),
            new("test", Boot: true, GroundSweep239: true));
        var state = new State215(1, new(3, 5, .47), new(1300, 2300, -20),
            Attitude215.Pose(1.1, -.02, -.63), default, new(.08, .045, .18), default, 6, 70, .12, default);
        var a = plant.Map(g, state, null);
        var ext = a.Extra!.Value;
        var b = a with { Time = 1.01, Roll = -.99, Pitch = -.13, Yaw = 2.4, Steer = -.16,
            Rider = new(-.07, .19, .23), Extra = ext with { Height = .40, FootExtension = .63 } };
        double start = plant.Ground239(shape, a), end = plant.Ground239(shape, b);
        double lower = plant.SweptGround239(new(a, b, default, .01), start, end);
        for (int i = 0; i <= 500; i++)
        {
            double u = i / 500d;
            double Interpolate(double x, double y) => x + (y - x) * u;
            var at = a with { Roll = Interpolate(a.Roll, b.Roll), Pitch = Interpolate(a.Pitch, b.Pitch),
                Yaw = Interpolate(a.Yaw, b.Yaw), Steer = Interpolate(a.Steer, b.Steer), Rider = a.Rider + (b.Rider - a.Rider) * u,
                Extra = ext with { Height = Interpolate(ext.Height, b.Extra!.Value.Height), FootExtension = u * .63 } };
            Assert.True(plant.Ground239(shape, at) >= lower - 1e-12);
        }
        var c = a with { Yaw = a.Yaw - 2, Extra = ext with { FootExtension = .91 } };
        Assert.Equal(start, plant.Ground239(shape, c), 12);
        Assert.Equal(start, plant.SweptGround239(new(a, c, default, .01), start, start), 12);
    }

    private static Geometry215 Geometry() => new(new Geometry214(147, 70, .45, 26.4, 52.7, new(0, .21),
        new(.7, -.12), new(-.6, -.12), .33, .008, .7), Axes215.All);
}
