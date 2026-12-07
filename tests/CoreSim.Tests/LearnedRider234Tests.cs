using SpeedwayHandling;
using Xunit;

namespace CoreSim.Tests;

[Trait("Shard", "trajectory")]
public sealed class LearnedRider234Tests
{
    [Fact]
    public void SpeculationPreservesActiveAndIrrevocableCommandsWithIndependentFifo()
    {
        Command215 prior = new(new(.02f, .8f), new(.02, -.03, 0));
        Command215 pending = new(new(-.01f, .15f), new(.06, -.05, 0));
        Command215 proposal = new(new(.03f, .45f), new(.10, 0, 0));
        Activation215[] issued = [new(1.0, 1.05, prior), new(1.06, 1.11, pending)];
        State215 root = new(1.08, new(5, 6, 0), new(700, 200, 0), Attitude215.Pose(.3, .11, -.4),
            new(-8, 1, 23), new(.03, -.05, 0), new(2, 3, 5), 4, 25, .02, prior, 1);
        var (state, queue) = PendingAction234.Compact(root, issued, proposal, .05);

        Assert.Equal(root with { Next = 0 }, state);
        Assert.Equal(issued[1], queue[0]);
        Assert.Equal(new Activation215(root.Time, root.Time + .05, proposal), queue[1]);
        Assert.Equal(1, root.Next);
        queue[0] = default;
        Assert.Equal(pending, issued[1].Command);
    }

    [Fact]
    public void SpeculationDoesNotReapplyAnAlreadyActiveCommand()
    {
        Activation215[] issued = [new(1, 1.05, default)];
        State215 root = new(2, default, default, Attitude215.Pose(0, 0, 0), default, default,
            default, 0, 0, 0, default, issued.Length);
        var (_, queue) = PendingAction234.Compact(root, issued, default, .05);

        Assert.Equal(new Activation215(2, 2.05, default), Assert.Single(queue));
    }
}
