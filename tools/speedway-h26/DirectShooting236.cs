using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Pulse236(double Center, double HalfWidth, double Drive, double Steering, Vec215 Rider, double Foot);
    private sealed record Candidate236(string Id, int Warm, Pulse236[] Pulses);
    private sealed record Shot236(string Id, Candidate236 Plan, Metrics48 First, Metrics48[] Windows, double Seconds,
        double End, string Stop, int Steps, string Commands);

    private static Command215 Perturb236(Command215 command, double elapsed, IEnumerable<Pulse236> pulses, bool foot)
    {
        double drive = command.Bike.Drive, steer = command.Bike.SteeringRadians, boot = command.LeftFoot;
        var target = command.Target;
        foreach (var p in pulses)
        {
            double gain = Smooth37(1 - Math.Abs(elapsed - p.Center) / p.HalfWidth);
            drive += gain * p.Drive;
            steer += gain * p.Steering;
            target += p.Rider * gain;
            boot += gain * p.Foot;
        }
        return new(new((float)Math.Clamp(steer, -Steering217.MaximumSteeringRadians, Steering217.MaximumSteeringRadians),
            (float)Math.Clamp(drive, 0, 1)), new(Math.Clamp(target.X, -.22, .22),
            Math.Clamp(target.Y, -.20, .20), Math.Clamp(target.Z, -.18, .18)))
        {
            LeftFoot = foot ? Math.Clamp(boot, 0, 1) : 0
        };
    }

    private static CanonicalRun46 Shoot236(Lab38 lab, Geometry215 g, Start47 start, ClockPlan46 clock, string id,
        Activation215[] commands, bool allowStandingLaunch = false)
    {
        var world = new Propagator46(lab, g, clock, start.Seed, allowStandingLaunch: allowStandingLaunch);
        while (!world.Done) world.Advance(commands);
        return world.Result(id, start.Seed, commands.TakeWhile(x => x.Requested <= world.State.State.Time + ReviewTolerance46).ToArray());
    }

    private static void Exact236(Lab38 lab, string output, string? selected)
    {
        var neutral = Matched236(lab);
        var nominal = Nominal236(lab);
        var b = CompleteB236(lab);
        var prior = Load236(lab, "continuation-00", Source236(lab, "sport/continuation/continuation-00.json.gz"), Carrier234(lab));
        var window = Original229(lab, "recovery", "recovery-21").Trial.Window;
        var first = window with { Start = neutral.Tape.Seed.Distance };
        var firstSeed = new Start47(neutral.Tape.Seed, Prefix234(neutral.Tape, neutral.Tape.Seed.State.Time),
            neutral.Tape.Clock, null, neutral.Tape.Clock.Review!.Anchor!.Value);
        var bSeed = new Start47(b.Tape.Seed, Prefix234(b.Tape, b.Tape.Seed.State.Time), b.Tape.Clock, null, b.Tape.Clock.Review!.Anchor!.Value);
        Screen("prior-exit", firstSeed, [neutral.Tape, prior.Tape], first, 1, 18, true);
        Screen("B-root", bSeed, [b.Tape], window with { Start = bSeed.Seed.Distance }, 1, 16, true);
        foreach (int band in new[] { 110, 120 })
        {
            var source = HighSource236(lab, band);
            var reached = ReviewAt236(source, HighRoot236(lab, band));
            Screen($"reached-{band}", reached, [source.Tape], window with { Start = reached.Seed.Distance }, 1, 14, false);
        }
        var link = ReviewAt236(nominal, neutral.Tape.Seed);
        Screen("two-straights", link, [nominal.Tape], first, 2, 28, true, rounds: 2);
        Screen("four-straights", link, [nominal.Tape], first, 4, 48, true, rounds: 2);

        void Screen(string stage, Start47 seed, Tape48[] warms, Window48 firstWindow, int intervals, double seconds,
            bool precise, int rounds = 3)
        {
            if (selected is not null && stage != selected) return;
            var folder = Path.Combine(output, stage);
            Directory.CreateDirectory(folder);
            var windows = Enumerable.Range(0, intervals).Select(n => Shift231(firstWindow, n) with
            { Start = n == 0 ? firstWindow.Start : Shift231(firstWindow, n - 1).Finish }).ToArray();
            var clock = End229(seed.Clock, seed.Seed.State.Time + seconds, windows[^1].Finish);
            var search = new List<Shot236>();
            var parents = warms.Select((_, i) => new Candidate236($"{stage}-control-{i}", i, [])).ToArray();
            search.AddRange(parents.Select(Evaluate));
            double duration = search.Where(r => r.First.Completed).Select(r => r.First.Seconds ?? seconds).DefaultIfEmpty(seconds).Min();
            double controlTime = duration;
            for (int round = 0; round < rounds; round++)
            {
                var elite = parents;
                int length = intervals == 1 ? 24 : 20;
                var proposed = Enumerable.Range(0, length).Select(i =>
                {
                    var p = elite[i % elite.Length];
                    int key = i + round * length + 1;
                    double U(int radix) => Radical47(key, radix);
                    double center = (i % 4) switch
                    {
                        0 => duration - .2 - 1.4 * U(3),
                        1 => .25 + Math.Min(4, duration * .54) * U(3),
                        2 => duration * (.33 + .59 * U(3)),
                        _ => duration * (.06 + .84 * U(3))
                    };
                    if (!precise) center = .05 + Math.Min(4.0, duration) * U(3);
                    double scale = precise ? (i % 3 == 0 ? .15 : i % 3 == 1 ? .45 : 1) : 1;
                    double drive = (i % 4 == 0 && precise ? .48 * U(2) : (U(2) - .45) * (precise ? .38 : 1)) * scale;
                    double steering = (U(5) - .5) * (precise ? .021 : .15) * scale;
                    var rider = new Vec215(U(7) - .45, U(11) - .5, U(13) - .5) * (precise ? .037 * scale : .18);
                    if (i % 4 == 0 && precise) { steering *= .04; rider *= .09; }
                    var pulse = new Pulse236(Math.Max(.05, center), .24 + (precise ? 1.2 : .95) * U(17),
                        drive, steering, rider, (U(19) - .5) * (precise ? .075 : .36) * scale);
                    return new Candidate236($"{stage}-{round:0}-{i:00}", p.Warm, [.. p.Pulses, pulse]);
                }).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(Evaluate).ToArray();
                search.AddRange(proposed);
                var ordered = search.OrderByDescending(x => x.Windows.Count(w => w.Completed))
                    .ThenBy(x => x.Windows[^1].Completed ? x.Windows[^1].Seconds : -x.End).ToArray();
                // Keep one strong time arm and viable peak branches in the mutation pool.
                parents = ordered.Take(4).Concat(search.Where(x => x.First.Completed)
                    .OrderByDescending(x => x.First.PeakKph).Take(2))
                    .Concat(ordered.Where(x => !x.First.Completed && x.End >= ordered.Max(y => y.End) - 25)
                        .OrderByDescending(x => x.First.PeakKph).Take(2))
                    .DistinctBy(x => x.Id).Select(x => x.Plan).ToArray();
                duration = ordered[0].First.Seconds ?? Math.Clamp(ordered[0].Seconds + 1.2, 2, controlTime);
                Console.WriteLine($"{stage} round {round + 1}: {ordered.Count(x => x.Windows[^1].Completed)}/{search.Count} complete");
            }
            var unique = search.GroupBy(t => t.Commands).Select(rows => rows.First()).ToArray();
            var selections = unique.OrderByDescending(x => x.Windows.Count(w => w.Completed))
                .ThenBy(x => x.Windows[^1].Completed ? x.Windows[^1].Seconds : -x.End).Take(3)
                .Concat(unique.OrderByDescending(x => x.First.PeakKph).Take(2))
                .Concat(unique.Where(x => x.Id.Contains("-control-"))).DistinctBy(x => x.Id).ToArray();
            foreach (var row in selections)
            {
                var g = Carrier234(lab);
                var issued = Compile(row.Plan);
                var live = Shoot236(lab, g, seed, clock, row.Id, issued);
                var tape = Capture229(lab, g, row.Id, clock, live);
                var replay = Replay48(lab, g, tape);
                var score = RecordC236(lab, g, replay.Motion.Flight, seed.Seed, firstWindow, 9);
                var scores = windows.Length == 1 ? [score.Score] : windows.Select(w =>
                    RecordC236(lab, g, replay.Motion.Flight, seed.Seed, w, 20).Score).ToArray();
                Save(Path.Combine(folder, row.Id + ".json.gz"), new { Row = row, Tape = tape, score.Profile, Scores = scores,
                    CommandOnly = true, Replayed = Digest46(lab, g, clock, replay),
                    Rejection = DescribeRejection45(g, live.Rejected) }, true);
            }
            Save(Path.Combine(folder, "trials.json"), new
            {
                Root = seed.Seed, LastForces = seed.Last, Pending = seed.Queue.Skip(seed.Seed.State.Next),
                Windows = windows, Proposals = search.Count, Unique = unique.Length, Trials = unique,
                Archived = selections.Select(x => x.Id)
            });

            Shot236 Evaluate(Candidate236 plan)
            {
                var g = Carrier234(lab);
                var r = Shoot236(lab, g, seed, clock, plan.Id, Compile(plan));
                var f = r.Motion.Flight;
                var metrics = windows.Select(w => Observe48(g, r, w) with { Stop = f.Stop }).ToArray();
                return new(plan.Id, plan, metrics[0], metrics, f.Final.State.Time - seed.Seed.State.Time, f.Final.Distance,
                    f.Stop, f.Steps.Length, Hash46(r.Motion.Tape.Skip(seed.Queue.Length)));
            }

            Activation215[] Compile(Candidate236 plan)
            {
                var warm = warms[plan.Warm];
                double time = seed.Seed.State.Time;
                long slot = (long)Math.Round((time - seed.ReviewAnchor) / Cadence38);
                var queue = new List<Activation215>(seed.Queue);
                var baseRows = warm.Tape.Where(x => x.Requested >= time - ReviewTolerance46).ToArray();
                int cursor = 0;
                for (int n = 0; n < (int)Math.Ceiling(seconds / Cadence38); n++)
                {
                    double request = seed.ReviewAnchor + (slot + n) * Cadence38;
                    while (cursor + 1 < baseRows.Length && baseRows[cursor + 1].Requested <= request + ReviewTolerance46) cursor++;
                    var c = baseRows.Length == 0 ? seed.Seed.State.Command : baseRows[cursor].Command;
                    if (!precise && n < 20 && plan.Pulses.Length > 0)
                    {
                        // Each candidate chooses a separately mutated first-second continuation.
                        double amount = Math.Clamp(.46 + 2.4 * plan.Pulses[0].Drive, 0, 1);
                        if (n < 5) c = c with { Bike = c.Bike with { Drive = (float)amount } };
                    }
                    c = Perturb236(c, request - time, plan.Pulses, true);
                    queue.Add(new(request, request + ReactionSeconds216, c));
                }
                return queue.ToArray();
            }
        }
    }
}
