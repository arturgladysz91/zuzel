namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Reached48(string Name, double SpeedKph, Start47 Start);
    private sealed record Coast48(double MinKph, double MaxKph, double Mean, double Min, double Max, int Samples);
    private sealed record ForcePulse48(string Name, double StartKph, double StartStation, double Drive, double SteeringDelta,
        double ActiveSeconds, double? Along, double? Curvature, double? FrontMin, double? RearSlip, double? Inward,
        double? HeadingError, double? YawRate, double EndStation, double Ground, double Boundary, string Stop);
    private sealed record Envelope48(Coast48[] Coast, ForcePulse48[] Cases);

    private static Reached48[] HighStates48(Lab38 lab, Geometry215 g, Tape48 trace, CanonicalRun46 run)
    {
        var h = Horizon47(lab);
        var f = run.Motion.Flight;
        int[] reviews = Reviews48(run, trace.Clock).Where(i => f.Distances[i] >= h.Exit && f.Distances[i] < h.Next).ToArray();
        return new[] { 95d, 100, 105, 110, 115, 120, 130 }.Select(target =>
        {
            int i = reviews.MinBy(i => Math.Abs(Speed38(f.Steps[i].After, g) - target));
            return new Reached48($"straight-{target:0}", Speed38(f.Steps[i].After, g), AtReview48(run, trace.Clock, i));
        }).ToArray();
    }

    private static void MeasureForces48(Lab38 lab, Geometry215 g, string output)
    {
        var h = Horizon47(lab);
        var pair = FastExit48(lab);
        var fast = AsTape48("fast-straight", pair.Diagnostic);
        var whole = AsTape48("C onset 40", Onset48(lab, 40));
        var archives = new[] { fast, whole, AsTape48("fast-preparation", pair.Recoverable), AsTape48("C-07", Hub48(lab, "C-07")) };
        var starts = archives.AsParallel().AsOrdered().WithDegreeOfParallelism(4).SelectMany(trace =>
        {
            var motion = Replay48(lab, g, trace);
            if (trace == fast) return HighStates48(lab, g, trace, motion);
            var f = motion.Motion.Flight;
            int[] reviews = Reviews48(motion, trace.Clock).ToArray();
            double[] stations = trace == whole ? [h.Exit - 13, h.Exit, h.Next - 19, h.Next + 9] :
                trace.Name == "C-07" ? [h.Exit - 7, h.Exit + 6, h.Next + 12] : [h.Next - 30, h.Next - 7, h.Next + 1];
            return stations.Where(s => s <= f.Final.Distance).Select(s =>
            {
                int i = reviews.MinBy(i => Math.Abs(f.Distances[i] - s));
                return new Reached48($"{trace.Name}@{s:F1}", Speed38(f.Steps[i].After, g), AtReview48(motion, trace.Clock, i));
            }).ToArray();
        }).ToArray();
        var pulses = (from at in starts from drive in new[] { 0d, .33, .67, 1 } from steer in new[] { -.045, 0, .045 }
                      select (at, drive, steer)).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(probe =>
        {
            var (at, drive, steering) = probe;
            var start = at.Start;
            double now = Review47(start.ReviewAnchor, start.Seed.State.Time);
            double end = now + .23;
            var settle = start.Queue.Length == 0 ? start.Seed.State.Command : start.Queue[^1].Command;
            var requested = settle with { Bike = new((float)Steering39(settle.Bike.SteeringRadians + steering), (float)drive) };
            var queue = start.Queue.Append(new Activation215(now, now + ReactionSeconds216, requested)).ToArray();
            var clock = start.Clock with { FinishMeters = null };
            var input = new ReferenceTape46(at.Name, start.Seed, queue, end, null, "#228 reached force probe");
            var run = ReplayCanonical46(lab, g, input, clock, controllerStop: end);
            var flight = run.Motion.Flight;
            var steps = flight.Steps.Where(r => r.Before.Time >= now + ReactionSeconds216 - 1e-10).ToArray();
            double elapsed = steps.Sum(s => s.Plan.Duration);
            double? along = elapsed < 1e-7 ? null : (Speed38(steps[^1].After, g) - Speed38(steps[0].Before, g)) / (3.6 * elapsed);
            var s = flight.Final.State;
            var road = lab.Course.Mark(s, g);
            var last = steps.LastOrDefault();
            var record = new ForcePulse48(at.Name, at.SpeedKph, start.Seed.Distance, drive, steering, elapsed, along,
                last is null ? null : Difference38(Heading38(last.After), Heading38(steps[0].Before)) /
                    Math.Max(.001, elapsed * Speed38(last.After, g) / 3.6),
                last is null ? null : steps.Min(r => r.Forces.Front.Normal), last?.Forces.RearSlip,
                last is null ? null : ProjectForce42(g, last.After, last.Forces).MaximumInward,
                Difference38(Heading38(s), road.Road.Heading), road.AngularVelocity, flight.Final.Distance,
                flight.Ground, flight.Boundary, flight.Stop);
            return record;
        }).ToArray();
        var coast = new[] { 70d, 85, 95, 105, 115, 125 }.Select(low =>
        {
            var subset = pulses.Where(r => r.SteeringDelta == 0 && r.Drive == 0 && r.StartKph >= low &&
                r.StartKph < low + 10 && r.ActiveSeconds >= .15 && r.Along.HasValue).Select(r => -r.Along!.Value).ToArray();
            return new Coast48(low, low + 10, subset.Length == 0 ? 0 : subset.Average(),
                subset.Length == 0 ? 0 : subset.Min(), subset.Length == 0 ? 0 : subset.Max(), subset.Length);
        }).ToArray();
        Save(Path.Combine(output, "force-states.json.gz"), starts, true);
        Save(Path.Combine(output, "force-envelope.json"), new Envelope48(coast, pulses));
    }
}
