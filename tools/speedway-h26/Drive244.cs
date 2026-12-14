using StateR = SpeedwayHandling.ReducedPlant236.State;
using ForceR = SpeedwayHandling.ReducedPlant236.Force;
namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Plan244(int Launch, int Power, bool OmitSpin=false, double ForwardMeters=.045, bool StartArc=false);

    // Estimate usable drive after the FIFO. The ratio at rest is ill-conditioned.
    // Instead use the measured force budget and clutch state during spin-up.
    private static double Launch244(StateR delayed, ForceR force, double mass)
    {
        double support = force.FrontN / (mass * Gravity216);
        double utilization = Math.Sqrt(force.FxRear*force.FxRear + force.FyRear*force.FyRear) /
            Math.Max(1,force.Details238!.RearCapacity);
        double pitch = delayed.Pitch + Cadence38 * Math.Max(0, delayed.Extra!.Value.PitchRate);
        double balance = Math.Abs(delayed.Roll) + .24*Math.Abs(delayed.RollRate);
        // Keep the initial crank run-up. Once the clutch is taking torque and
        // the front has recovered, spend the remaining longitudinal reserve.
        if (force.ClutchTorque <= 0 || force.EngineRpm >= 4000) return .44;
        double room = Smooth37(support/.16) * (1-Smooth37((pitch-.006)/.006)) *
            (1-Smooth37((balance-.10)/.12)) * (1-Smooth37((utilization-.70)/.25));
        return .44 + .56*room;
    }

    internal static double Risk244(double frontFraction, double rearN, double air, double gap,
        double pitchRate, double rollRate)
    {
        if (frontFraction <= 0 && rearN <= 0) return 8;
        double lift = AirRisk243(air,gap,pitchRate);
        double low = Math.Max(0,1-frontFraction/.10);
        return low*low*(.04+Math.Max(0, Math.Abs(rollRate)-.85)) + lift*lift;
    }
}
