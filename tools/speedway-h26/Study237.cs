using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record ExitFork237(string Name, double Target, Start47 Review, Checkpoint38 Crossing, Forces215 CrossingForces);
    private sealed record ExitTune237(string Id, string Arm, int Fork, double ReleaseLead, double Drive, double RollGain,
        double RateGain, double Direction, double Forward, double Steering, double Widen, double Recovery, int Warm = 0);
    private sealed record ExitResult237(ExitTune237 Plan, Metrics48 First, Metrics48 Second, double? LinkedSeconds,
        string Stop, string Commands, double End, double Elapsed, int Steps);
    private sealed record ExitRun237(ExitResult237 Row, Checkpoint38 Seed, Activation215[] Commands, ClockPlan46 Clock,
        double? Refusal, Checkpoint38 End);

    private static void Study237(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "exit": Exit237(lab, output); break;
            case "reaction-front": ReactionFront237(lab, output); break;
            case "mechanics": Mechanics237(lab, output); break;
            case "rotation" when arguments.Length == 2: Rotation237(lab, output, arguments[1]); break;
            case "cost" when arguments.Length == 2: RotationCost237(lab, output, arguments[1]); break;
            case "settled" when arguments.Length == 2: Settled237(lab, output, arguments[1]); break;
            default: throw new ArgumentException("Expected exit, reaction-front, mechanics, rotation, cost or settled. Rotation and cost need the mechanics directory. Settled needs the A-0 tape.");
        }
    }

    private static string Source237(Lab38 lab, string suffix) => Source46(lab, 236, suffix);

    private static void Exit237(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var original = Load236(lab, "B-root-2-08", Source237(lab, "exact/B-root/B-root-2-08.json.gz"), g);
        var old = CompleteB236(lab);
        var nominal = Nominal236(lab);
        var prior = Load236(lab, "prior-exit-2-16", Source237(lab, "exact/prior-exit/prior-exit-2-16.json.gz"), g);
        var stock = Load236(lab, "limit-17-875", Source46(lab, 229, "limit/limit-17-875.json.gz"), lab.Geometry(true));
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = original.Tape.Seed.Distance };
        var next = Shift231(w, 1) with { Start = w.Finish };
        var total = next with { Start = w.Start };
        var firstBaseline = Observe48(g, original.Replay, w);
        var reference = new[] { nominal, old, original, prior, stock }.Select(x => new { x.Id, Exact = true,
            CommandOnly = true, x.Tape.Expected, Replayed = Digest46(lab, x.Plant, x.Tape.Clock, x.Replay),
            First = Observe48(x.Plant, x.Replay, w), Second = Observe48(x.Plant, x.Replay, next),
            CommonStationSeconds = Observe48(x.Plant, x.Replay, total).Seconds }).ToArray();
        Save(Path.Combine(output, "references.json"), reference);

        var extended = Extend(original);
        var comparator = Extend(old);
        double[] targets = [w.NextExit - 12, w.NextExit, w.NextExit + 5, w.NextExit + 10, w.NextExit + 15, w.Finish];
        string[] names = ["before-exit", "exit", "plus-05", "plus-10", "plus-15", "plus-22"];
        var forks = Reached(extended);
        var comparisons = Reached(comparator);
        var reserves = PrefixMinima48(lab, g, extended.Replay.Motion.Flight, 0);
        var oldReserves = PrefixMinima48(lab, g, comparator.Replay.Motion.Flight, 0);
        Save(Path.Combine(output, "forks.json.gz"), new { First = w, Second = next,
            Original = original.Tape.Seed, Main = Describe(extended, forks), Old = Describe(comparator, comparisons),
            BeforeNewAction = forks.Select(x => Unavoidable(g, x)) }, true);
        var basis = Basis233(lab);
        var referencePolicy = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var line = Autonomous48(lab).Proposal;
        var envelope = Envelope233(lab);
        var stockWarm = old.Replay.Motion.Flight;
        var pendingDigest = new List<ExitRun237>();
        ExitRun237[] warmPool = [];

        ExitTune237 Plain(string id, int fork) => new(id, "A", fork, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var a = forks.Select((_, i) => Evaluate(Plain($"A-{i}", i), extended, forks)).ToArray();
        var comparisonRuns = comparisons.Select((_, i) => Evaluate(Plain($"old-A-{i}", i), comparator, comparisons)).ToArray();
        pendingDigest.AddRange(a);
        pendingDigest.AddRange(comparisonRuns);
        SaveStage("refine", a.Concat(comparisonRuns).ToArray(), all: true);

        var d = Campaign("D", 60, i => i % 3, (i, fork) => Tune("D", i, fork));
        var c = Campaign("C", 60, i => i % forks.Length, (i, fork) => Tune("C", i, fork));
        warmPool = a.Concat(d).Concat(c).GroupBy(x => x.Row.Plan.Fork).SelectMany(group => group
            .OrderBy(x => x.Row.LinkedSeconds ?? double.PositiveInfinity).ThenByDescending(x => x.Row.End).Take(3)).ToArray();
        var b = Campaign("B", 72, i => warmPool[i % warmPool.Length].Row.Plan.Fork, (i, fork) =>
            Tune("B", i, fork) with { Warm = i % warmPool.Length });
        // The unbroken improved carrier prefix remains in every new candidate.
        Save(Path.Combine(output, "summary.json"), new { FirstBaseline = firstBaseline, Original = original.Tape.Seed,
            Rows = pendingDigest.Select(x => x.Row), Windows = new[] { w, next } });

        ExitRun237[] Campaign(string arm, int count, Func<int, int> index, Func<int, int, ExitTune237> tune)
        {
            var jobs = Enumerable.Range(0, count).AsParallel().AsOrdered().WithDegreeOfParallelism(5)
                .Select(i => Evaluate(tune(i, index(i)), extended, forks)).ToArray();
            pendingDigest.AddRange(jobs);
            SaveStage(arm, jobs, all: false);
            var unique = jobs.Select(x => x.Row.Commands).Distinct().Count();
            Console.WriteLine($"{arm} {unique} unique, {jobs.Count(x => x.Row.Second.Completed)} complete, high {jobs.Max(x => x.Row.Second.PeakKph):F2}");
            return jobs;
        }

        ExitTune237 Tune(string arm, int i, int fork)
        {
            double U(int radix) => Radical47(i + 1, radix);
            return new($"{arm}-{i:00}", arm, fork, 14 + 31 * U(3), .50 + .50 * U(2), .06 + .18 * U(5),
                .013 + .034 * U(7), .022 + .095 * U(11), -.014 + .169 * U(13),
                .051 * (U(17) - .45), .52 * U(19), .1 + .85 * U(23));
        }

        ExitRun237 Evaluate(ExitTune237 tune, SourceMotion236 prefix, ExitFork237[] reached)
        {
            var plant = Carrier234(lab);
            var fork = reached[tune.Fork].Review;
            var clock = End229(fork.Clock, original.Tape.Seed.State.Time + 32, next.Finish);
            fork = fork with { Clock = clock };
            CanonicalRun46 suffix;
            if (tune.Arm == "A")
                suffix = RunLine47(lab, plant, basis, fork, line, next.Finish);
            else if (tune.Arm == "D")
            {
                var policy = referencePolicy with { Id = tune.Id, Guide = line with { Drive = null }, Mode = Guidance48.Legacy };
                suffix = Run48(lab, plant, basis, fork, policy, envelope, next.Finish,
                    intervention: (at, baseRef) =>
                    {
                        double reach = next.Entry - at.Station;
                        double before = at.Station - next.Exit;
                        double boost = Smooth37((before + 5) / 18) * Smooth37((reach - tune.ReleaseLead + 7) / 19);
                        double prep = Smooth37((tune.ReleaseLead + 9 - reach) / 23) * (1 - Smooth37((-reach - 8) / 28));
                        double factor = 1 - .13 * Math.Min(at.Rescue, 5);
                        double outward = Outward231(at.State, plant, at.Body.Road.Heading);
                        double outer = Outer231(lab, plant, at.State);
                        double edgePressure = Smooth37((2.3 - outer) / 1.65) * Smooth37((outward - .35) / 1.8);
                        var pose = baseRef.Rider;
                        double x = pose.X + Math.Max(boost, prep) * factor * (tune.Forward - pose.X);
                        double drive = baseRef.Drive + boost * factor * (tune.Drive - baseRef.Drive);
                        drive += prep * factor * (.27 * tune.Recovery - drive) * .75;
                        drive *= 1 - .62 * edgePressure;
                        double lean = baseRef.Roll - .11 * prep * factor - .16 * edgePressure;
                        return baseRef with { Drive = (float)Math.Clamp(drive, 0, 1), Roll = Math.Clamp(lean, -.86, .72),
                            Rider = pose with { X = Math.Clamp(x, -.22, .22) } };
                    }, outsideLine: (_, _) => s => Lane44(lab, basis.Route, s) - (.38 + 2.4 * tune.Widen) *
                        Smooth37((s - next.Exit + 18) / 31) * Smooth37((next.Entry - s - 19) / 21));
            }
            else if (tune.Arm == "B")
            {
                var warm = warmPool[tune.Warm];
                var elapsed = warm.Row.Second.Completed ? warm.Row.Elapsed - (fork.Seed.State.Time - original.Tape.Seed.State.Time)
                    : Math.Clamp(warm.Row.Elapsed - (fork.Seed.State.Time - original.Tape.Seed.State.Time), 1.0, 12);
                double U(int radix) => Radical47(tune.Warm + int.Parse(tune.Id.AsSpan(2)) + 1, radix);
                double center = tune.Warm % 4 == 0 ? Math.Max(.15, elapsed - .15 - 1.2 * U(7)) : .05 + elapsed * U(3);
                var pulse = new Pulse236(center, .25 + 1.1 * U(11), (tune.Drive - .66) * .55, tune.Steering * .18,
                    new((tune.Forward - .06) * .20, (U(13) - .5) * .018, (U(17) - .5) * .018), (U(19) - .5) * .06);
                var issued = warm.Commands.Where(q => q.Requested >= fork.Seed.State.Time - ReviewTolerance46).ToArray();
                var queue = new List<Activation215>(fork.Queue);
                long slot = (long)Math.Round((fork.Seed.State.Time - fork.ReviewAnchor) / Cadence38);
                int ix = 0;
                for (int i = 0; i < 430; i++)
                {
                    double time = fork.ReviewAnchor + (slot + i) * Cadence38;
                    if (time >= clock.RawEnd!.Value) break;
                    while (ix + 1 < issued.Length && issued[ix + 1].Requested <= time + ReviewTolerance46) ix++;
                    var cmd = issued.Length == 0 ? fork.Seed.State.Command : issued[ix].Command;
                    queue.Add(new(time, time + ReactionSeconds216, Perturb236(cmd, time - fork.Seed.State.Time, [pulse], true)));
                }
                suffix = Shoot236(lab, plant, fork, clock, tune.Id, queue.ToArray());
            }
            else
            {
                var world = new Propagator46(lab, plant, clock, fork.Seed);
                var queue = fork.Queue;
                long slot = (long)Math.Round((fork.Seed.State.Time - fork.ReviewAnchor) / Cadence38);
                double time = fork.ReviewAnchor + slot * Cadence38;
                while (!world.Done)
                {
                    if (world.State.State.Time >= time - ReviewTolerance46)
                    {
                        var at = world.State;
                        var s = at.State;
                        double mapped = at.Distance - Half44;
                        var source = at.Distance < w.Finish ? original.Replay.Motion.Flight : stockWarm;
                        double phase = at.Distance < w.Finish ? at.Distance : mapped + 5 * tune.Recovery;
                        int k = Array.BinarySearch(source.Distances, phase);
                        k = Math.Clamp(k < 0 ? ~k : k, 0, source.Steps.Length - 1);
                        var example = source.Steps[k].After;
                        var feed = example.Command;
                        double distance = next.Entry - at.Distance;
                        double coast = Smooth37((tune.ReleaseLead + 5 - distance) / 18);
                        double engage = Smooth37((at.Distance - next.Exit + 4) / 15) * (1 - coast);
                        double approach = coast * (1 - Smooth37((-distance - 21) / 28));
                        double drive = feed.Bike.Drive + engage * (tune.Drive - feed.Bike.Drive);
                        drive = drive + approach * (.30 * tune.Recovery - drive);
                        double angle = RollRate36(s, plant.Motion(s).BodyRate);
                        double desired = RollRate36(example, plant.Motion(example).BodyRate);
                        var road = lab.Course.Mark(s, plant).Road;
                        var oldRoad = lab.Course.Mark(example, plant).Road;
                        double actualError = Difference38(Heading38(s), road.Heading);
                        double targetError = Difference38(Heading38(example), oldRoad.Heading);
                        double edge = Outer231(lab, plant, s);
                        double outward = Outward231(s, plant, road.Heading);
                        double pressure = Smooth37((2.6 - edge) / 1.9) * Smooth37((outward - .35) / 1.7);
                        drive *= 1 - .65 * pressure;
                        var pose = feed.Target;
                        double steer = feed.Bike.SteeringRadians + tune.RollGain * (example.Pose.Roll - .22 * pressure - s.Pose.Roll) +
                            tune.RateGain * (desired - angle) + tune.Direction * Difference38(targetError, actualError) +
                            tune.Steering * approach;
                        var cmd = feed with { Bike = new((float)Math.Clamp(steer, -.37, .37), (float)Math.Clamp(drive, 0, 1)),
                            Target = pose with { X = Math.Clamp(pose.X + Math.Max(approach, engage) * (tune.Forward - pose.X), -.22, .22) } };
                        queue = [.. queue, new(time, time + ReactionSeconds216, cmd)];
                        time = fork.ReviewAnchor + ++slot * Cadence38;
                    }
                    world.Advance(queue);
                }
                suffix = world.Result(tune.Id, fork.Seed, queue);
            }
            var trace = prefix.Replay.Motion.Flight;
            int kCut = Array.FindIndex(trace.Steps, step => step.After == fork.Seed.State);
            var reserve = (prefix.Id == original.Id ? reserves : oldReserves)[kCut];
            var merge = Join48(prefix.Replay, suffix, prefix.Tape.Seed, 0, kCut + 1, reserve);
            var f = merge.Motion.Flight;
            var window = Observe48(plant, merge, next) with { Stop = f.Stop };
            var row = new ExitResult237(tune, Observe48(plant, merge, w), window, Observe48(plant, merge, total).Seconds,
                f.Stop, Hash46(suffix.Motion.Tape.Skip(fork.Queue.Length)), f.Final.Distance,
                f.Final.State.Time - original.Tape.Seed.State.Time, f.Steps.Length);
            return new(row, prefix.Tape.Seed, merge.Motion.Tape, clock, ControllerStop46(suffix), f.Final);
        }

        void SaveStage(string arm, ExitRun237[] rows, bool all)
        {
            var folder = Path.Combine(output, arm);
            Directory.CreateDirectory(folder);
            var distinct = rows.GroupBy(x => (x.Row.Plan.Fork, x.Row.Commands, Old: x.Row.Plan.Id.StartsWith("old-")))
                .Select(x => x.First()).ToArray();
            var useful = all ? distinct : distinct.OrderBy(x => x.Row.LinkedSeconds ?? double.PositiveInfinity)
                .ThenByDescending(x => x.Row.End).Take(3).Concat(distinct.OrderByDescending(x => x.Row.Second.PeakKph).Take(2))
                .DistinctBy(x => x.Row.Plan.Id).ToArray();
            foreach (var x in useful)
            {
                var id = x.Row.Plan.Id;
                var restored = ReplayCanonical46(lab, g, new ReferenceTape46(id, x.Seed, x.Commands,
                    x.Clock.RawEnd!.Value, x.Clock.FinishMeters, "#237 unbroken linked command history"),
                    x.Clock, controllerStop: x.Refusal);
                if (restored.Motion.Flight.Final != x.End || restored.Motion.Flight.Steps.Length != x.Row.Steps)
                    throw new InvalidDataException($"Linked replay diverged for {id}.");
                var tape = Capture229(lab, g, id, x.Clock, restored) with { RefusalTime = x.Refusal };
                var replay = Replay48(lab, g, tape);
                var data = RecordC236(lab, g, replay.Motion.Flight, tape.Seed, total, 10);
                Save(Path.Combine(folder, id + ".json.gz"), new { x.Row, Tape = tape, CommandOnly = true, data.Profile,
                    data.Score, Replayed = Digest46(lab, g, tape.Clock, replay) }, true);
            }
            Save(Path.Combine(folder, "trials.json"), new { Proposals = rows.Length, Unique = distinct.Length,
                Trials = distinct.Select(x => x.Row), Archived = useful.Select(x => x.Row.Plan.Id) });
        }

        SourceMotion236 Extend(SourceMotion236 source)
        {
            var end = source.Replay.Motion.Flight.Final.State.Time + .085;
            var clock = End229(source.Tape.Clock, end);
            var tape = source.Tape with { Clock = clock };
            return source with { Tape = tape, Replay = Replay48(lab, g, tape, enforce: false) };
        }

        object Unavoidable(Geometry215 plant, ExitFork237 x)
        {
            var start = x.Review;
            double until = start.Seed.State.Time + ReactionSeconds216;
            var clock = End229(start.Clock, until);
            var run = Shoot236(lab, plant, start, clock, x.Name, start.Queue);
            var f = run.Motion.Flight;
            return new { x.Name, EarliestPossibleActivation = until, Anchor = start.Seed, End = f.Final, f.Boundary,
                f.Stop, LegalBeforeActivation = f.Final.State.Time >= until - 1e-9,
                Rejected = DescribeRejection45(plant, run.Rejected) };
        }

        ExitFork237[] Reached(SourceMotion236 source) => targets.Select((target, i) =>
        {
            var f = source.Replay.Motion.Flight;
            int index = Array.FindIndex(f.Distances, d => d >= target);
            if (index < 0) throw new InvalidDataException($"No accepted crossing at {target}.");
            int review = Reviews48(source.Replay, source.Tape.Clock).FirstOrDefault(n => n >= index, -1);
            if (review < 0) review = Reviews48(source.Replay, source.Tape.Clock).Last(n => n < index);
            return new ExitFork237(names[i], target, AtReview48(source.Replay, source.Tape.Clock, review),
                new(f.Steps[index].After, f.Distances[index]), f.Steps[index].Forces);
        }).ToArray();

        object Describe(SourceMotion236 trace, ExitFork237[] options) => options.Select(x =>
        {
            var s = x.Review.Seed.State;
            var road = lab.Course.Mark(s, g).Road;
            return new { x.Name, x.Target, x.Crossing, x.CrossingForces, AtRequest = x.Review.Seed,
                x.Review.Last, Kph = Speed38(s, g), s.Pose.Roll, RollRate = RollRate36(s, g.Motion(s).BodyRate),
                Outward = Outward231(s, g, road.Heading), Width = Frame.PhysicalPosition(road), Outer = Outer231(lab, g, s),
                HeadingError = Difference38(Heading38(s), road.Heading), Pending = x.Review.Queue.Skip(s.Next),
                CrossingPending = trace.Tape.Tape.Where(cmd => cmd.Requested < x.Crossing.State.Time - ReviewTolerance46)
                    .Skip(x.Crossing.State.Next) };
        });
    }
}
