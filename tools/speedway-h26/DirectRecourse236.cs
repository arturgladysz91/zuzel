using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record RecourseTune236(string Id, double BoostEnd, double Drive, double RollGain, double RateGain,
        double HeadingGain, double Forward, double Shift, double EarlySteering, double TurnDrive);
    private sealed record RecourseRow236(RecourseTune236 Tune, Metrics48 Metrics, double Elapsed, string Commands,
        int Steps, JsonTiming234 Timing, double ControllerCpu, double PlantCpu);

    private static void Targeted236(Lab38 lab, string output)
    {
        var b = CompleteB236(lab);
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window;
        var historical = b.Replay.Motion.Flight;
        var roots = new[]
        {
            new Start47(b.Tape.Seed, Prefix234(b.Tape, b.Tape.Seed.State.Time), b.Tape.Clock, null, b.Tape.Clock.Review!.Anchor!.Value),
            ReviewAt236(HighSource236(lab, 110), HighRoot236(lab, 110)),
            ReviewAt236(HighSource236(lab, 120), HighRoot236(lab, 120))
        };
        foreach ((string camp, Start47 root) in new[] { ("boost-b", roots[0]), ("recover-110", roots[1]), ("recover-120", roots[2]) })
        {
            string folder = Path.Combine(output, camp);
            Directory.CreateDirectory(folder);
            var first = w with { Start = root.Seed.Distance };
            var clock = End229(root.Clock, root.Seed.State.Time + 16, w.Finish);
            bool boost = camp == "boost-b";
            var initial = Enumerable.Range(0, 60).Select(i =>
            {
                double U(int radix) => Radical47(i + 1, radix);
                return new RecourseTune236($"{camp}-{i:00}", boost ? 430.4 + (i < 25 ? 4.2 : 11) * U(2) : root.Seed.Distance + 3 + 8 * U(2),
                    boost ? .40 + .60 * U(3) : .03 + .85 * U(3), .05 + .22 * U(5), .012 + .06 * U(7),
                    .02 + .20 * U(11), .03 + .18 * U(13), 7 * (U(17) - .55), .045 * (U(19) - .46), .32 * U(23));
            }).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(tune => Run(tune).row).ToArray();
            var unique = initial.GroupBy(x => x.Commands).Select(x => x.First()).ToArray();
            var best = unique.OrderBy(x => x.Metrics.Seconds ?? double.PositiveInfinity).ThenByDescending(x => x.Metrics.End)
                .Take(3).Concat(unique.OrderByDescending(x => x.Metrics.PeakKph).Take(2)).DistinctBy(x => x.Tune.Id).ToArray();
            foreach (var target in best)
            {
                var (row, run, plant) = Run(target.Tune);
                var tape = Capture229(lab, plant, row.Tune.Id, clock, run);
                var proof = Replay48(lab, plant, tape);
                var scored = RecordC236(lab, plant, proof.Motion.Flight, root.Seed, first, 9);
                Save(Path.Combine(folder, row.Tune.Id + ".json.gz"), new { Row = row, Tape = tape, scored.Score,
                    scored.Profile, CommandOnly = true, Replayed = Digest46(lab, plant, clock, proof) }, true);
            }
            Save(Path.Combine(folder, "trials.json"), new { Root = root.Seed, Pending = root.Queue.Skip(root.Seed.State.Next),
                Proposed = initial.Length, Unique = unique.Length, Trials = unique, Archived = best.Select(x => x.Tune.Id) });
            Console.WriteLine($"{camp}: {unique.Count(x => x.Metrics.Completed)}/{unique.Length} complete");

            (RecourseRow236 row, CanonicalRun46 run, Geometry215 plant) Run(RecourseTune236 tune)
            {
                var g = Carrier234(lab);
                var world = new Propagator46(lab, g, clock, root.Seed);
                var queue = root.Queue;
                var timings = new List<double>();
                double clockStart = root.Seed.State.Time;
                long slot = (long)Math.Round((clockStart - root.ReviewAnchor) / Cadence38);
                double review = root.ReviewAnchor + slot * Cadence38;
                while (!world.Done)
                {
                    if (world.State.State.Time >= review - ReviewTolerance46)
                    {
                        long cpu = ThreadTicks43(), wall = Stopwatch.GetTimestamp();
                        var at = world.State;
                        var cmd = Action(at);
                        queue = [.. queue, new(review, review + ReactionSeconds216, cmd)];
                        world.DecisionCpu += ThreadTicks43() - cpu;
                        double ms = Stopwatch.GetElapsedTime(wall).TotalMilliseconds;
                        // Timing is intentionally held outside the mechanical digest.
                        timings.Add(ms);
                        review = root.ReviewAnchor + ++slot * Cadence38;
                    }
                    world.Advance(queue);
                }
                var run = world.Result(tune.Id, root.Seed, queue);
                var f = run.Motion.Flight;
                var score = Observe48(g, run, first) with { Stop = f.Stop };
                var ordered = timings.Order().ToArray();
                double P(double v) => ordered.Length == 0 ? 0 : ordered[(int)Math.Ceiling(ordered.Length * v) - 1];
                var timing = new JsonTiming234(ordered.Length, P(.5), P(.95), P(.99), P(1), ordered.Count(t => t > 50));
                return (new(tune, score, f.Final.State.Time - clockStart, Hash46(queue.Skip(root.Queue.Length)), f.Steps.Length,
                    timing, run.ControllerCpu, run.IntegrationCpu), run, g);

                Command215 Action(Checkpoint38 at)
                {
                    var s = at.State;
                    double fromRoot = at.Distance - root.Seed.Distance;
                    // Reuse the warm actuator values by spatial matching, then close
                    // the measured lean and direction errors with direct rate feedback.
                    double phase = at.Distance + tune.Shift * Smooth37((at.Distance - tune.BoostEnd) / 25) *
                        Smooth37((w.NextExit - at.Distance) / 23);
                    int ix = Array.BinarySearch(historical.Distances, phase);
                    ix = Math.Clamp(ix < 0 ? ~ix : ix, 0, historical.Steps.Length - 1);
                    var sample = historical.Steps[ix].After;
                    var m = g.Motion(s);
                    var guide = g.Motion(sample);
                    Command215 feed = sample.Command;
                    double pre = Smooth37((tune.BoostEnd + 4 - at.Distance) / 8) * (1 - Smooth37((430 - at.Distance) / 4));
                    if (!boost) pre = Smooth37((tune.BoostEnd + 3 - at.Distance) / 7);
                    double throttle = feed.Bike.Drive + pre * (tune.Drive - feed.Bike.Drive);
                    double turnBlend = Smooth37((at.Distance - tune.BoostEnd) / 17) *
                        (1 - Smooth37((at.Distance - w.Entry - 16) / 34));
                    throttle += turnBlend * tune.TurnDrive;
                    double roll = tune.RollGain * (sample.Pose.Roll - s.Pose.Roll) +
                        tune.RateGain * (RollRate36(sample, guide.BodyRate) - RollRate36(s, m.BodyRate));
                    double direction = tune.HeadingGain * Difference38(Heading38(sample), Heading38(s));
                    double steer = feed.Bike.SteeringRadians + roll + direction + tune.EarlySteering * pre;
                    // A physically reached rolling prefix supplies the first few review commands.
                    if (boost && fromRoot < 7)
                    {
                        var cmd = b.Tape.Tape.LastOrDefault(x => x.Requested <= s.Time + ReviewTolerance46);
                        if (cmd.Time > 0) return cmd.Command;
                    }
                    var rider = feed.Target;
                    double posture = Math.Max(pre, turnBlend) * (1 - Smooth37((at.Distance - w.Entry - 20) / 40));
                    return new(new((float)Math.Clamp(steer, -.37, .37), (float)Math.Clamp(throttle, 0, 1)),
                        rider with { X = Math.Clamp(rider.X + posture * (tune.Forward - rider.X), -.22, .22) })
                    { LeftFoot = feed.LeftFoot };
                }
            }
        }
    }
}
