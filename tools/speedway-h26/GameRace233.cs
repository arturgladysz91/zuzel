using System.Diagnostics;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Race233(Lab38 lab, string output)
    {
        var archive = Archive232(lab, 232, "speed/B/B-100-0-commands.json.gz");
        var g = Plant233(lab, GamePhysics232.Find("B"), Exact233);
        var source = Replay48(lab, g, archive);
        var f = source.Motion.Flight;
        var indices = Reviews48(source, archive.Clock).ToArray();
        var reserves = PrefixMinima48(lab, g, f, 0);
        var window = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = archive.Seed.Distance };
        var guide = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var basis = Basis233(lab);
        var envelope = Envelope233(lab);
        double longest = 0, current = 0;
        for (int i = 0; i < f.Steps.Length; i++)
        {
            double station = f.Distances[i];
            var row = f.Steps[i];
            if (station < window.Exit || station > window.Entry) continue;
            var s = row.After;
            var mark = lab.Course.Mark(s, g);
            double edge = Outer231(lab, g, s);
            double prior = Outer231(lab, g, row.Before);
            double swept = Math.Min(edge, prior) - H36Footprint.TransportBound(g, row) / 2;
            bool aligned = mark.Road.OffsetMeters >= .81 * (Frame.PhysicalWidthMeters(mark.Road) - 1) &&
                Math.Abs(Outward231(s, g, mark.Road.Heading)) <= .95 && swept >= .85 &&
                Math.Abs(RollRate36(s, g.Motion(s).BodyRate)) <= .75 && row.Forces.Front.Normal >= 185;
            if (aligned && s.Command.Bike.Drive >= .30)
                current += i == 0 ? 0 : f.Distances[i] - f.Distances[i - 1];
            else current = 0;
            longest = Math.Max(longest, current);
        }
        Save(Path.Combine(output, "corridor.json"), new { Source = archive.Name, StableAcceleratingMeters = longest,
            AlignedFraction = .81, SweptOuterMinimum = .85, NoOutsideWidthSweep = true });
        var directory = Path.Combine(output, "tapes");
        Directory.CreateDirectory(directory);
        var rows = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(i =>
        {
            double fork = window.Exit + new[] { 1d, 6, 11, 16, 21, 28 }[i % 6];
            int cut = indices.MinBy(j => Math.Abs(f.Distances[j] - fork));
            var at = AtReview48(source, archive.Clock, cut);
            string id = $"B-{i:00}";
            int band = new[] { 105, 110, 115, 120 }[(i / 6) % 4];
            var candidate = Candidate48(id, guide.Guide, 281 + i, band, 85 + 4 * Radical47(i + 1, 11));
            double lead = 12 + 30 * Radical47(i + 1, 3);
            float drive = (float)(.6 + .4 * Radical47(i + 1, 7));
            var second = i >= 48 ? Shift231(window, 1) : null;
            double finish = second?.Finish ?? window.Finish;
            var clock = End229(archive.Clock, at.Seed.State.Time + 27, finish);
            var live = Run48(lab, g, basis, at with { Clock = clock }, candidate, envelope, finish,
                periodic: (state, _) => i % 3 != 1 && state.Distance >= window.Entry + 36 ? guide : candidate,
                intervention: Boost);
            var combined = Join48(source, live, archive.Seed, 0, cut + 1, reserves[cut]);
            var tape = Capture229(lab, g, id, clock, combined);
            var replay = Replay48(lab, g, tape);
            var after = Observe48(g, replay, window) with { Stop = combined.Motion.Flight.Stop };
            string commandDigest = Hash46(tape.Tape);
            Save(Path.Combine(directory, id + ".json.gz"), new { Id = id, Tape = tape, CommandOnly = true,
                Profile = ProfileLine47(lab, g, replay, 10), live.Decisions,
                Rejected = DescribeRejection45(g, live.Rejected) }, true);
            Console.WriteLine($"{id}: {after.PeakKph:F2} km/h at peak, {after.End:F1} m");
            return new { Id = id, Band = band, candidate, lead, drive, Fork = at.Seed, CommandDigest = commandDigest,
                Metrics = after, Second = second is null ? null : Observe48(g, replay, second),
                Exact = SameMotion46(tape.Expected, Digest46(lab, g, clock, replay)) };

            RollReference36 Boost(ReferenceContext44 c, RollReference36 r)
            {
                double phase = c.Station - Half44 * Math.Floor(c.Station / Half44);
                double toTurn = Half44 - phase;
                if (phase < lab.Bend.Length || toTurn < lead || c.Rescue > 0 ||
                    c.FrontLoad < 165 || Math.Abs(c.RollRate) > .85 || c.Aperture < .06 || Math.Abs(c.Slip) > .28) return r;
                double outward = Outward231(c.State, g, c.Body.Road.Heading);
                double edge = Outer231(lab, g, c.State);
                if (outward > 1 || edge < .85 + Math.Max(0, outward) * .35) return r;
                return r with { Drive = Math.Max(r.Drive, drive * (float)Smooth37((toTurn - lead) / 6)) };
            }
        }).ToArray();
        Save(Path.Combine(output, "racing.json"), new { Trials = rows,
            UniqueHistories = rows.Select(r => r.CommandDigest).Distinct().Count(), Source = archive.Name });
    }

    private static void Recourse233(Lab38 lab, string output)
    {
        var old = Archive232(lab, 232, "speed/B/B-100-0-commands.json.gz");
        var baseline = ReadPlain214<Speed232Result[]>(Source46(lab, 232, "speed-B.json"))
            .Single(r => r.Plan.Id == "B-100-0").Plan;
        var stock = lab.Geometry(true);
        var g = Plant233(lab, GamePhysics232.Find("B"), Exact233);
        var boost = AsTape48("B reached approach", FastExit48(lab).Diagnostic);
        var start = Match232(new Start47(boost.Seed, [], boost.Clock, null, boost.Clock.Review!.Anchor!.Value), stock, g);
        var input = new ReferenceTape46(boost.Name, start.Seed, boost.Tape, boost.Clock.RawEnd!.Value,
            boost.Clock.FinishMeters, "fast-straight matched B propagation");
        var source = ReplayCanonical46(lab, g, input, boost.Clock, controllerStop: boost.RefusalTime);
        if (start.Seed != old.Seed) throw new InvalidOperationException("The approaches do not share the same root.");
        var f = source.Motion.Flight;
        var reserves = PrefixMinima48(lab, g, f, 0);
        var historic = Original229(lab, "recovery", "recovery-21");
        var window = historic.Trial.Window with { Start = start.Seed.Distance };
        var indices = Reviews48(source, boost.Clock).Where(i => f.Distances[i] < window.Entry).ToArray();
        if (indices.Length == 0) throw new InvalidOperationException("No pre-entry reviews were physically reached.");
        var basis = Basis233(lab);
        var envelope = Envelope233(lab);
        var dir = Path.Combine(output, "tapes");
        Directory.CreateDirectory(dir);
        var proposals = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(i =>
        {
            double target = new[] { 102.5, 105, 107.5, 110, 115, 120 }[i % 6];
            int cut = indices.MinBy(j => Math.Abs(Speed38(f.Steps[j].After, g) - target));
            var at = AtReview48(source, boost.Clock, cut);
            var q = Radical47(i + 1, 3) - .5;
            var plan = baseline with
            {
                Id = $"recourse-{i:00}", EntryLead = baseline.EntryLead + 9 * q,
                CoastFraction = Math.Max(.55, baseline.CoastFraction + .35 * (Radical47(i + 1, 5) - .5)),
                Direction = Math.Max(.3, baseline.Direction + .55 * (Radical47(i + 1, 7) - .5)),
                Forward = baseline.Forward + .10 * (Radical47(i + 1, 11) - .5),
                Guide = baseline.Guide with { Damping = baseline.Guide.Damping + 2.4 * q }
            };
            double handoff = window.Entry + 27 + 23 * Radical47(i + 1, 13);
            var clock = End229(boost.Clock, start.Seed.State.Time + 18, window.Finish);
            var suffix = Run48(lab, g, basis, at with { Clock = clock }, plan, envelope, window.Finish,
                periodic: (state, _) => state.Distance >= handoff ? historic.Trial.Plan : plan);
            var combined = Join48(source, suffix, start.Seed, 0, cut + 1, reserves[cut]);
            var tape = Capture229(lab, g, plan.Id, clock, combined);
            var replay = Replay48(lab, g, tape);
            var metric = Observe48(g, replay, window) with { Stop = combined.Motion.Flight.Stop };
            Save(Path.Combine(dir, plan.Id + ".json.gz"), new { Tape = tape, CommandOnly = true, suffix.Decisions,
                Profile = ProfileLine47(lab, g, replay, 10), Rejected = DescribeRejection45(g, suffix.Rejected) }, true);
            Console.WriteLine($"{plan.Id}: {metric.PeakKph:F2} km/h at peak, {metric.End:F1} m");
            return new { Plan = plan, SourceSpeedKph = Speed38(at.Seed.State, g), Fork = at.Seed, handoff,
                Metrics = metric, CommandDigest = Hash46(tape.Tape),
                Exact = SameMotion46(tape.Expected, Digest46(lab, g, clock, replay)) };
        }).ToArray();
        Save(Path.Combine(output, "recourse.json"), new { Trials = proposals,
            UniqueHistories = proposals.Select(r => r.CommandDigest).Distinct().Count(), Source = boost.Name });
    }

    private sealed record Held233(string Name, double SpeedDelta, double LaneDelta, double RiderMassDelta,
        double Soil, double Accuracy, int HoldEvery = 0);

    private static void Robust233(Lab38 lab, string output)
    {
        var policy = Autonomous48(lab).Proposal;
        var options = Exact233;
        var trials = Enumerable.Range(1, 20).Select(i => new Held233($"fresh-{i:00}",
            1.8 * (Radical47(i, 2) - .5), .55 * (Radical47(i, 3) - .5),
            12 * (Radical47(i, 5) - .5), i % 5 == 0 ? .06 : 0, 1)).ToArray();
        var skills = new[] { new Held233("skill-reference", .12, .02, 0, 0, 1),
            new Held233("skill-imprecise", .12, .02, 0, 0, .94),
            new Held233("skill-slow-review", .12, .02, 0, 0, .94, 8) };
        Save(Path.Combine(output, "freeze.json"), new { Model = RaceModel233("B"), Options = options,
            Policy = policy, Held = trials, SkillComparisons = skills });
        var basis = Basis233(lab);
        var results = trials.Concat(skills).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(trial =>
        {
            var g = Plant233(lab, RaceModel233("B") with { SoilResistance = trial.Soil },
                options with { RiderAccuracy = trial.Accuracy, SkipReviewEvery = trial.HoldEvery }, trial.RiderMassDelta);
            var start = Seed233(lab, g, trial.SpeedDelta, trial.LaneDelta);
            var live = RunLine47(lab, g, basis, start, policy, Four45);
            var tape = Capture229(lab, g, trial.Name, start.Clock, live);
            var replay = Replay48(lab, g, tape);
            var f = live.Motion.Flight;
            bool full = f.Final.Distance >= Four45;
            double? time = full ? AtPhase43(lab, g, live.Motion, 4 * Frame.LapMeters).Time - AtPhase43(lab, g, live.Motion, 0).Time : null;
            var laps = Enumerable.Range(0, Math.Clamp((int)Math.Floor(f.Final.Distance / Frame.LapMeters), 0, 4))
                .Select(i => Lap44(lab, g, live.Motion, i)).ToArray();
            Save(Path.Combine(output, trial.Name + ".json.gz"), new { Trial = trial, Tape = tape, CommandOnly = true,
                Laps = laps, live.Decisions, Profile = ProfileLine47(lab, g, replay, 21),
                Rejected = DescribeRejection45(g, live.Rejected) }, true);
            Console.WriteLine($"{trial.Name}: {f.Final.Distance:F2} m {f.Stop}");
            return new { trial, Full = full, Time = time, Laps = laps, Digest = tape.Expected,
                Exact = SameMotion46(tape.Expected, Digest46(lab, g, start.Clock, replay)), f.Stop };
        }).ToArray();
        Save(Path.Combine(output, "robustness.json"), results);
    }

    private static void Multi233(Lab38 lab, string output)
    {
        var basis = Basis233(lab);
        var baseline = Autonomous48(lab);
        var seeds = Enumerable.Range(0, 4).Select(i =>
        {
            var g = Plant233(lab, RaceModel233("B"), Exact233);
            return (g, Start: Seed233(lab, g, .08 * (i - 1.5), .025 * (i - 1.5)));
        }).ToArray();
        _ = RunLine47(lab, seeds[0].g, basis, seeds[0].Start with
        { Clock = End229(seeds[0].Start.Clock, seeds[0].Start.Seed.State.Time + .35) }, baseline.Proposal, Four45);
        var jobs = new[] { (1, 1), (4, 1), (4, 4) }.Select(batch =>
        {
            using var process = Process.GetCurrentProcess();
            var before = process.TotalProcessorTime;
            var watch = Stopwatch.StartNew();
            var work = seeds.Take(batch.Item1).ToArray();
            var runs = batch.Item2 == 1 ? work.Select(One).ToArray() :
                work.AsParallel().AsOrdered().WithDegreeOfParallelism(batch.Item2).Select(One).ToArray();
            double elapsed = watch.Elapsed.TotalSeconds;
            double cpu = (process.TotalProcessorTime - before).TotalSeconds;
            var receipts = runs.Select((row, i) => new
            {
                row.Run.ControllerCpu, row.Run.IntegrationCpu, row.AllocatedBytes, Timing = Timing44(row.Run.Decisions),
                Complete = row.Run.Motion.Flight.Final.Distance >= Four45,
                Digest = Digest46(lab, work[i].g, work[i].Start.Clock, row.Run)
            }).ToArray();
            return new { Motorcycles = batch.Item1, Workers = batch.Item2, WallSeconds = elapsed,
                ProcessCpuSeconds = cpu, Runs = receipts };
        }).ToArray();
        Save(Path.Combine(output, "multi.json"), new { SharedWorld = false, MutualContact = false, LiveControllers = true, Jobs = jobs });

        (CanonicalRun46 Run, long AllocatedBytes) One((Geometry215 g, Start47 Start) root)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            var run = RunLine47(lab, root.g, basis, root.Start, baseline.Proposal, Four45);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            return (run, allocated);
        }
    }
}
