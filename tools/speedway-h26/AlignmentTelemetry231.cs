using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Motion231(double Time, double Station, double X, double Y, double Kph, float Drive, double Fraction,
        double Outer, double Outward, double Direction, double Heading, double Roll, double RollRate, double YawRate,
        double Curvature, double Tangential, double Inward, double FrontNormal, double RearNormal,
        double FrontFx, double FrontFy, double RearFx, double RearFy, double RearSlip, double RearSlipAngle, double Steering);
    private sealed record Corridor231(Motion231? Alignment, Motion231? Nearest, Motion231? Release, double AccelerationMeters,
        double StableMeters, double? MinimumSweptOuter, double? PeakKph, double? ExitPlus22Kph,
        double EarlyHeadingDegrees, double WholeHeadingDegrees, double LatePeakCurvature, double MeanHeadingError,
        Work229 BendWork, Work229 StraightWork);

    private static double Outer231(Lab38 lab, Geometry215 g, State215 s)
    {
        var a = H36Footprint.Parts(g, s);
        Span<MechanicalCapsule> capsules = stackalloc MechanicalCapsule[a.Length];
        for (int i = 0; i < a.Length; i++) capsules[i] = a[i].Project();
        return lab.Track.ProjectedOuterClearance(capsules);
    }

    private static void Save231Witness(Lab38 lab, Geometry215 g, string output, Tape48 trace,
        CanonicalRun46 run, Window48[] ranges)
    {
        var f = run.Motion.Flight;
        var marks = f.Steps.Zip(f.Distances).ToArray();
        var straight = ranges.Select((w, index) =>
        {
            var selected = marks.Where(x => x.Second >= w.Exit && x.Second <= w.Entry);
            double? previous = null;
            var rows = selected.Select(x =>
            {
                var (step, station) = x;
                double outerBefore = previous ?? Outer231(lab, g, step.Before);
                double outerAfter = Outer231(lab, g, step.After);
                previous = outerAfter;
                return new { Station = station, step.After.Time, step.After.Center,
                    Kph = Speed38(step.After, g), step.Before.Command.Bike.Drive,
                    SweptOuter = Math.Min(outerBefore, outerAfter) - H36Footprint.TransportBound(g, step) * .5 };
            }).ToArray();
            return new { Straight = index + 1, w.Exit, w.Entry, Intervals = rows };
        }).ToArray();
        Save(Path.Combine(output, trace.Name + ".sweeps.json.gz"), new { trace.Name, Exact = true, CommandOnly = true,
            Replayed = Digest46(lab, g, trace.Clock, run), Straights = straight, AcceptedEnd = f.Final,
            Balance = Balance46(f, g), Accepted = marks.Select(x => new { x.First.After, Station = x.Second }) }, true);
    }

    private static Run231 Save231(Lab38 lab, Geometry215 g, string output, Plan231 p, string name, ClockPlan46 clock,
        Checkpoint38 fork, CanonicalRun46 run, Window48 first, int windows, List<Review231> log)
    {
        var f = run.Motion.Flight;
        int carried = name.StartsWith("limit-", StringComparison.Ordinal) ? 2 : 0;
        var ranges = Enumerable.Range(-carried, windows + carried).Select(i => Shift231(first, i)).ToArray();
        var metrics = ranges.Select(w => Observe48(g, run, w)).ToArray();
        var result = new Run231(p.Id, p, name, run.Motion.Seed, fork, metrics[carried], metrics,
            ranges.Select(Measure).ToArray(), run.ControllerCpu, run.IntegrationCpu, ControllerStop46(run).HasValue,
            DescribeRejection45(g, run.Rejected));
        var tape = Capture229(lab, g, p.Id, clock, run);
        var reductions = new List<object>();
        var decisions = run.Decisions.ToDictionary(r => r.Time);
        var details = log.GroupBy(r => r.Time).ToDictionary(a => a.Key, a => a.ToArray());
        for (int i = 1; i < tape.Tape.Length; i++)
        {
            var command = tape.Tape[i];
            if (tape.Tape[i - 1].Command.Bike.Drive - command.Command.Bike.Drive < .10f ||
                !decisions.TryGetValue(command.Requested, out var decision)) continue;
            details.TryGetValue(command.Requested, out var selected);
            reductions.Add(new { Previous = tape.Tape[i - 1].Command.Bike.Drive, New = command.Command.Bike.Drive,
                decision, ActiveAt = command.Time, Attempts = selected });
        }
        Save(Path.Combine(output, p.Id + ".json.gz"), new { Result = result, Tape = tape, Ranges = ranges, Decisions = run.Decisions,
            Control = log, DriveReductions = reductions, Profile = f.Steps.Select((r, i) => (r, i))
                .Where(x => x.i % 12 == 0 || x.i == f.Steps.Length - 1).Select(x => Sample(x.r, f.Distances[x.i])).ToArray(),
            Balance = Balance46(f, g) }, true);
        Console.WriteLine($"{p.Id}: {f.Final.Distance:F2} m {result.First.PeakKph:F2} km/h aligned {result.Corridors[carried].Alignment?.Station:F2}, {result.Corridors[carried].AccelerationMeters:F2} m, {f.Stop}");
        return result;

        Motion231 Sample(Step215 r, double distance, double? margin = null)
        {
            var s = r.After;
            var road = lab.Course.Mark(s, g).Road;
            var m = g.Motion(s);
            var v = r.Midpoint.Momentum.Plane.Norm / g.Base.Mass;
            double inward = Inward229(g, r);
            return new(s.Time, distance, s.Center.X, s.Center.Y, Speed38(s, g), r.Before.Command.Bike.Drive,
                (road.OffsetMeters + 1) / Frame.PhysicalWidthMeters(road), margin ?? Outer231(lab, g, s),
                Outward231(s, g, road.Heading), Heading38(s), s.Pose.Yaw, s.Pose.Roll, RollRate36(s, m.BodyRate),
                m.WorldRate.Z, inward / Math.Max(1e-8, v * v), Along(r), inward,
                r.Forces.Front.Normal, r.Forces.Rear.Normal, r.Forces.Front.Longitudinal, r.Forces.Front.Lateral,
                r.Forces.Rear.Longitudinal, r.Forces.Rear.Lateral, r.Forces.RearSlip,
                Math.Atan2(r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Side),
                    r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Forward)), s.Steer);
        }

        double Along(Step215 r) => (Speed38(r.After, g) - Speed38(r.Before, g)) / (3.6 * Duration215(r));

        Corridor231 Measure(Window48 w)
        {
            var rows = f.Steps.Zip(f.Distances).ToArray();
            var straight = rows.Where(x => x.Second >= w.Exit && x.Second <= w.Entry).ToArray();
            var bend = rows.Where(x => x.Second >= w.Entry && x.Second <= w.NextExit).ToArray();
            var alignment = rows.Where(x => x.Second >= w.Exit - 12 && x.Second <= w.Entry).ToArray();
            Motion231? aligned = null, nearest = null, reduction = null;
            double minOuter = double.PositiveInfinity, steady = 0, acceleration = 0, fastest = 0, runLength = 0, stableSince = 0, held = 0;
            double lastEnd = double.NaN, lastOuter = 0, high = 0;
            foreach (var (r, station) in alignment)
            {
                double outer = Outer231(lab, g, r.After);
                double prior = r.Before.Time == lastEnd ? lastOuter : Outer231(lab, g, r.Before);
                double swept = Math.Min(outer, prior) - H36Footprint.TransportBound(g, r) * .5;
                lastOuter = outer;
                lastEnd = r.After.Time;
                var s = Sample(r, station, outer);
                if (station >= w.Exit)
                {
                    minOuter = Math.Min(minOuter, swept);
                    fastest = Math.Max(fastest, s.Kph);
                    if (nearest is null || nearest.Outer > outer) nearest = s;
                    high = Math.Max(high, s.Drive);
                    if (reduction is null && high >= .35 && s.Drive <= .13) reduction = s;
                }
                bool stable = swept >= .50 + p.Extra - .035 && outer <= .50 + p.Extra + .70 && s.Fraction >= .82 &&
                    Math.Abs(s.Outward) <= .95 && Math.Abs(s.RollRate) <= .70 && Math.Abs(s.YawRate) <= .24 &&
                    Math.Abs(r.Forces.SteerRate) <= .28 && s.FrontNormal >= 185;
                if (!stable) { steady = 0; runLength = 0; continue; }
                if (steady == 0) stableSince = s.Time;
                double length = (r.After.Center - r.Before.Center).Plane.Norm;
                steady += station >= w.Exit ? length : 1e-12;
                held = Math.Max(held, steady);
                if (s.Time - stableSince >= .18 && aligned is null) aligned = s;
                runLength = station >= w.Exit && s.Tangential >= .50 && s.Drive >= .30 ? runLength + length : 0;
                acceleration = Math.Max(acceleration, runLength);
            }
            double Heading(IEnumerable<(Step215 First, double Second)> rs) => rs.Sum(x =>
                Difference38(Heading38(x.First.After), Heading38(x.First.Before))) * 180 / Math.PI;
            var late = bend.Where(x => x.Second >= w.Entry + 20).Select(x => x.First).ToArray();
            double ratio = lab.Fixture.Ratio, efficiency = Engine500Parameters.Default.Efficiency;
            int endIndex = Index43(f.Distances, w.Finish);
            return new(aligned, nearest, reduction, acceleration, held,
                double.IsFinite(minOuter) ? minOuter : null, fastest > 0 ? fastest : null,
                f.Final.Distance >= w.Finish && f.Steps.Length > 0 ? Speed38(f.Steps[endIndex].After, g) : null,
                Heading(bend.Where(x => x.Second <= w.Entry + 20)), Heading(bend),
                late.Length == 0 ? 0 : late.Max(r => Math.Abs(Inward229(g, r)) / Math.Pow(r.Midpoint.Momentum.Plane.Norm / g.Base.Mass, 2)),
                bend.Length == 0 ? 0 : bend.Average(x => Math.Abs(SlipAngle38(x.First.Midpoint))),
                Ledger229(g, bend.Select(x => x.First).ToArray(), ratio, efficiency),
                Ledger229(g, straight.Select(x => x.First).ToArray(), ratio, efficiency));
        }
    }
}
