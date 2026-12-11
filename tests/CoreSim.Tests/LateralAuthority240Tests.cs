using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "core")]
public sealed class LateralAuthority240Tests
{
    [Fact]
    public void DelayForecastObeysTheIrrevocableActivationAndKeepsTheNextRequestPending()
    {
        var g = new Geometry215(new Geometry214(147, 70, .45, 26.4, 52.7, new(0, .21),
            new(.7, -.12), new(-.6, -.12), .33, .008, .7), Axes215.All);
        var plant = new ReducedPlant236(g, new(0, 0, .21), 0, new(1.40, 9.0), new("forecast"));
        var a = new Command215(new(0, .30f), new(0, 0, 0));
        var b = new Command215(new(-.05f, .66f), new(.08, 0, 0));
        var pending = new Command215(new(.12f, .11f), new(-.08, .03, 0));
        var seed = new State215(1, new(0, 0, .50), new(1600, 0, 0), Attitude215.Pose(0, .01, -.06),
            default, new(.01, 0, .21), default, 6, 70, 0, a);
        var initial = plant.Map(g, seed, null);
        Activation215[] tape = [new(.97, 1.02, b), new(1.01, 1.06, pending)];
        var before = Study191.Forecast240(plant, initial, tape, .019, out _);
        var atDelay = Study191.Forecast240(plant, initial, tape, .05, out _);
        var noPending = Study191.Forecast240(plant, initial, [], .05, out _);
        Assert.Equal(a, before.Active);
        Assert.Equal(b, atDelay.Active);
        Assert.Equal(1, atDelay.Next);
        Assert.Equal(1.05, atDelay.Time, 12);
        Assert.NotEqual(noPending.Steer, atDelay.Steer);
        Assert.InRange(Math.Abs(atDelay.Steer - initial.Steer), 0, .075 + 1e-10);
    }
}
