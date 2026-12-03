using System.Diagnostics;

namespace SpeedwayHandling;

internal sealed record GamePhysics232(string Name, double CrankInertia, double RearInertia, double Pumping,
    double SoilResistance, bool DirectTyre, bool DeferredAuthority = false)
{
    internal static readonly GamePhysics232[] Main =
    [
        new("A", .010, .90, .0050, 0, false),
        new("B", .008, .70, .0085, 0, false),
        new("C", .010, .90, .0050, .12, false),
        new("D", .010, .90, .0050, 0, true),
        new("E", .008, .70, .0085, .12, false)
    ];

    internal static GamePhysics232 Find(string name) => Main.Single(m => m.Name == name);

    internal static double SoilShare(double normal, double lateralSpeed, double referenceSpeed, double coefficient)
    {
        double lateralSquared = lateralSpeed * lateralSpeed;
        return normal * coefficient * lateralSquared / (lateralSquared + referenceSpeed * referenceSpeed);
    }

    internal static (double Longitudinal, double Lateral) Tyre(double cap, double forwardSlip, double sideSlip,
        double forwardScale)
    {
        double longitudinal = forwardSlip / forwardScale;
        double denominator = Math.Sqrt(1 + longitudinal * longitudinal + sideSlip * sideSlip);
        return (cap * longitudinal / denominator, -cap * sideSlip / denominator);
    }
}

internal sealed class GameCost232
{
    [ThreadStatic] internal static GameCost232? Current;

    internal long Calls, MidpointIterations, ForceEvaluations, ClutchQueries, WheelIterations, ContactSearches,
        MidpointSplits, EventSplits, EnergySplits, Sweeps, DrivetrainTicks, TyreTicks, SupportTicks, ContactTicks, SweepTicks,
        PlantTicks;

    internal long Start() => Stopwatch.GetTimestamp();

    internal object Receipt() => new
    {
        Calls, MidpointIterations, ForceEvaluations, ClutchQueries, WheelIterations, ContactSearches,
        MidpointSplits, EventSplits, EnergySplits, Sweeps,
        StopwatchFrequency = Stopwatch.Frequency, PlantTicks, DrivetrainTicks, TyreTicks, SupportTicks, ContactTicks, SweepTicks
    };
}
