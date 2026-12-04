namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record OutsideTune236(string Id, double Target, double Gain, double Lead, double SettleGain,
        double AeroDrive, double Prepare);
    private sealed record OutsideResult236(OutsideTune236 Tune, Summary236 Score, Metrics48 Metrics,
        double MaxStraightFraction, double? ClosestSweptOuter, string Commands);

    private static void Outside236(Lab38 lab, string output)
    {
        var control = Matched236(lab);
        var original = Nominal236(lab);
        var root = ReviewAt236(original, control.Tape.Seed);
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = root.Seed.Distance };
        var clock = End229(root.Clock, root.Seed.State.Time + 18, w.Finish);
        var f = control.Replay.Motion.Flight;
        var probes = Enumerable.Range(0, 60).Select(i =>
        {
            double U(int radix) => Radical47(i + 1, radix);
            return new OutsideTune236($"outside-{i:00}", new[] { .75, .81, .86, .90 }[i % 4],
                (i % 2 == 0 ? -1 : 1) * (.003 + .020 * U(2)), 8 + 22 * U(3), .018 + .048 * U(5),
                .06 + .34 * U(7), 12 + 25 * U(11));
        }).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(x => Execute(x).Result).ToArray();
        var rows = probes.GroupBy(x => x.Commands).Select(x => x.First()).ToArray();
        var best = rows.OrderByDescending(x => x.Score.Corridor).ThenBy(x => x.Score.Time ?? double.PositiveInfinity)
            .Take(3).Concat(rows.OrderByDescending(x => x.MaxStraightFraction).Take(2))
            .Concat(rows.OrderByDescending(x => x.Metrics.PeakKph).Take(2)).DistinctBy(x => x.Tune.Id).ToArray();
        foreach (var row in best)
        {
            var (_, trace, g) = Execute(row.Tune);
            var tape = Capture229(lab, g, row.Tune.Id, clock, trace);
            var verify = Replay48(lab, g, tape);
            var receipt = RecordC236(lab, g, verify.Motion.Flight, root.Seed, w, 7);
            Save(Path.Combine(output, row.Tune.Id + ".json.gz"), new { Row = row, Tape = tape, receipt.Profile,
                CommandOnly = true, Replayed = Digest46(lab, g, clock, verify) }, true);
        }
        Save(Path.Combine(output, "trials.json"), new { Root = root.Seed, Proposed = probes.Length, Unique = rows.Length,
            Trials = rows, Archived = best.Select(x => x.Tune.Id) });
        Console.WriteLine($"Outside stage: {rows.Length} unique, {rows.Count(x => x.Metrics.Completed)} complete, {rows.Max(x => x.Score.Corridor):F2} m useful");

        (OutsideResult236 Result, CanonicalRun46 Run, Geometry215 Plant) Execute(OutsideTune236 tune)
        {
            var g = Carrier234(lab);
            var world = new Propagator46(lab, g, clock, root.Seed);
            var queue = root.Queue;
            long slot = (long)Math.Round((root.Seed.State.Time - root.ReviewAnchor) / Cadence38);
            double review = root.ReviewAnchor + slot * Cadence38;
            while (!world.Done)
            {
                if (world.State.State.Time >= review - ReviewTolerance46)
                {
                    var at = world.State;
                    var s = at.State;
                    var road = lab.Course.Mark(s, g).Road;
                    var pos = Frame.PhysicalPosition(road);
                    var outward = Outward231(s, g, road.Heading);
                    double progress = Smooth37((at.Distance - w.Exit + tune.Lead) / (tune.Lead + 5)) *
                        Smooth37((w.Entry - at.Distance - tune.Prepare + 8) / 18);
                    double gap = tune.Target * pos.WidthMeters - pos.InnerMeters;
                    double targetOut = Math.Clamp(.66 * gap, -1.6, 2.4) *
                        Smooth37((pos.OuterMeters - 1.15) / 1.10);
                    double signed = tune.Gain * Math.Clamp(targetOut - outward, -2.2, 2.2);
                    var warm = control.Tape.Tape.LastOrDefault(x => x.Requested <= review + ReviewTolerance46).Command;
                    int ix = Array.BinarySearch(f.Distances, at.Distance);
                    ix = Math.Clamp(ix < 0 ? ~ix : ix, 0, f.Steps.Length - 1);
                    var desired = f.Steps[ix].After;
                    var angle = RollRate36(s, g.Motion(s).BodyRate);
                    var prior = RollRate36(desired, g.Motion(desired).BodyRate);
                    double correction = tune.SettleGain * (desired.Pose.Roll - s.Pose.Roll) + .019 * (prior - angle);
                    double steering = warm.Bike.SteeringRadians + progress * (signed + correction);
                    double throttle = warm.Bike.Drive + progress * tune.AeroDrive *
                        Smooth37((pos.OuterMeters - 1.35) / 1.35) * (1 - Smooth37((Math.Abs(outward) - .55) / 1.05));
                    var c = warm with { Bike = new((float)Math.Clamp(steering, -.37, .37), (float)Math.Clamp(throttle, 0, 1)) };
                    queue = [.. queue, new(review, review + ReactionSeconds216, c)];
                    review = root.ReviewAnchor + ++slot * Cadence38;
                }
                world.Advance(queue);
            }
            var run = world.Result(tune.Id, root.Seed, queue);
            var actual = run.Motion.Flight;
            var metrics = Observe48(g, run, w) with { Stop = actual.Stop };
            var profile = RecordC236(lab, g, actual, root.Seed, w, 1);
            var straight = profile.Profile.Where(s => s.Station >= w.Exit && s.Station <= w.Entry).ToArray();
            return (new(tune, profile.Score, metrics, straight.Select(x => x.Measurement.Fraction).DefaultIfEmpty().Max(),
                straight.Length == 0 ? null : straight.Min(x => x.SweptOuter), Hash46(queue.Skip(root.Queue.Length))), run, g);
        }
    }
}
