using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

// Infinite tangent strip through the gate. Only road queries change.
internal sealed record Strip244(Vec214 Origin, double Heading, double Width, double GateInner)
{
    private readonly Vec214 axis = Vec214.Axis(Heading);
    internal RoadPoint Project(Vec214 xy) => new(0, 0, (xy-Origin).Dot(axis),
        GateInner - (xy-Origin).Dot(axis.Left) - TrackFrame.MeasurementLineFromInnerMeters, Heading, 0, 0);

    internal PhysicalTrackPosition Position(RoadPoint road)
    {
        double y = road.OffsetMeters + TrackFrame.MeasurementLineFromInnerMeters;
        return new(Width, y, Width-y, y/Width);
    }

    internal (double Inner, double Outer) Clearance(ReadOnlySpan<MechanicalCapsule> parts)
    {
        double inner = double.PositiveInfinity, outer = inner;
        double Distance(MeterPoint p) => GateInner - (new Vec214(p.X,p.Y)-Origin).Dot(axis.Left);
        foreach (var c in parts)
        {
            double a = Distance(c.Start), b = Distance(c.End);
            double margin = c.RadiusMeters + RacingLineGeometry.NumericalAllowanceMeters;
            inner = Math.Min(inner, Math.Min(a,b) - margin);
            outer = Math.Min(outer, Width - Math.Max(a,b) - margin);
        }
        return (inner, outer);
    }
}
