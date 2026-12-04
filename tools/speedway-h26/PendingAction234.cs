namespace SpeedwayHandling;

/// <summary>Copy just the irrevocable FIFO suffix for an isolated speculative rollout.</summary>
internal static class PendingAction234
{
    internal static (State215 State, Activation215[] Queue) Compact(State215 at,
        Activation215[] history, Command215 command, double delay)
    {
        int pending = history.Length - at.Next;
        var q = new Activation215[pending + 1];
        Array.Copy(history, at.Next, q, 0, pending);
        q[pending] = new(at.Time, at.Time + delay, command);
        return (at with { Next = 0 }, q);
    }
}
