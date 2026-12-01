namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record SearchSeed48(string Name, double ReachedPeak, Start47 Start, Window48 Window);
    private sealed record TrialArchive48(ScreenEntry48 Trial, Tape48 Tape, object? Rejected);

    private static Proposal47 Shape48(Proposal47 c, int i)
    {
        if (i % 3 == 0) return c with { Line = null, Adoption = 1 };
        if (c.Line is not { } line) return c;
        double p(int b) => 2 * Radical47(i + 1, b) - 1;
        ArcLine47 Change(ArcLine47 arc, int order) => arc with { Entry = Math.Clamp(arc.Entry + .75 * p(order), 7.4, 10.1),
            Apex = Math.Clamp(arc.Apex + (i % 3 == 1 ? .55 : 1.4) * p(order + 2), 5.2, 9.2),
            ApexAt = Math.Clamp(arc.ApexAt + (i % 3 == 1 ? 8 : 18) * p(order + 4), 27, 68),
            Exit = Math.Clamp(arc.Exit + .72 * p(order + 6), 7.2, 9.7),
            ExitSlope = Math.Clamp(arc.ExitSlope + .085 * p(order + 8), -.036, .14),
            SettleAt = Math.Clamp(arc.SettleAt + 5.5 * p(order + 10), 3, 21),
            TurnIn = Math.Clamp(arc.TurnIn + 9 * p(order + 12), 13, 35) };
        return c with { Line = line with { Family = i % 3 == 1 ? "early C" : "wider radius",
            First = Change(line.First, 3), Second = Change(line.Second, 5) }, Adoption = .32 + .65 * Radical47(i + 1, 29),
            Preview = c.Preview + 3 * p(31), Damping = c.Damping + 3 * p(37) };
    }

    private static Plan48 Candidate48(string id, Proposal47 basis, int i, double peak, double previousTarget)
    {
        double q(int b) => Radical47(i + 1, b);
        Guidance48 mode = i % 10 == 0 ? Guidance48.Legacy : (i % 3) switch
        { 0 => Guidance48.Force, 1 => Guidance48.EarlySlide, _ => Guidance48.MeasuredExit };
        var guide = mode == Guidance48.Legacy ? basis : Shape48(basis, i);
        if (mode == Guidance48.Legacy && guide.Drive is { } drive) guide = guide with { Drive = drive with { PeakKph = peak } };
        return new(id, mode, guide, 22 + 39 * q(3), .61 + .34 * q(5), .70 + .60 * q(7),
            .35 + 1.55 * q(11), -.014 + .105 * q(13), -.043 + .086 * q(17), .12 + .76 * q(19),
            previousTarget, 14 + 31 * q(23), peak);
    }

    private static SearchSeed48 PreEntry48(Lab38 lab, Tape48 source, CanonicalRun46 run, int index, string id, double reach)
    {
        var at = AtReview48(run, source.Clock, index);
        double origin = PhaseOrigin48(at.Seed.Distance, 0);
        return new(id, reach, at, Window48At(lab, at, origin));
    }

    private static void Search48(Lab38 lab, Geometry215 g, Plan45 basis, string output, string stage)
    {
        var envelope = ReadPlain214<Envelope48>(Path.Combine(output, "force-envelope.json"));
        var current = Onset48(lab, 40).Trial.Proposal;
        (SearchSeed48 Start, Plan48 Plan)[] cases;
        if (stage == "turn-in")
        {
            var diag = AsTape48("fast approach", FastExit48(lab).Diagnostic);
            var motion = Replay48(lab, g, diag);
            var f = motion.Motion.Flight;
            var reviews = Reviews48(motion, diag.Clock).ToArray();
            double[] peaks = [100, 105, 110, 115, 120, 130];
            cases = (from band in Enumerable.Range(0, peaks.Length) from n in Enumerable.Range(0, 10)
                     let reached = reviews.MinBy(j => Math.Abs(Speed38(f.Steps[j].After, g) - peaks[band]))
                     let rewind = new[] { 0d, 6, 12, 18, 8, 3, 14, 22, 30, 36 }[n]
                     let at = reviews.MinBy(j => Math.Abs(f.Distances[j] - (f.Distances[reached] - rewind)))
                     let setup = PreEntry48(lab, diag, motion, at, $"{peaks[band]:0} band minus {rewind:0} m", Speed38(f.Steps[reached].After, g))
                     select (setup, Candidate48($"turn-{peaks[band]:0}-{n:00}", current, band * 11 + n + 1, peaks[band], 85))).ToArray();
        }
        else
        {
            var historical = AsTape48("matched C" , Onset48(lab, 40));
            var root = AsTape48("autonomous C entry states", Autonomous48(lab));
            var main = Replay48(lab, g, historical);
            var autonomous = Replay48(lab, g, root);
            var f = autonomous.Motion.Flight;
            var reviews = Reviews48(autonomous, root.Clock).ToArray();
            double bend = lab.Bend.Length;
            var starts = new[]
            {
                new SearchSeed48("matched prior apex", Speed38(main.Motion.Seed.State, g), new(main.Motion.Seed,
                    historical.Tape.Where(q => q.Requested < main.Motion.Seed.State.Time - ReviewTolerance46).ToArray(),
                    historical.Clock, HistoricalStart47(lab, g, Read199<Evidence39>(ArchivePath47(lab)), ArchiveClock47(lab),
                        main.Motion.Seed.Distance - 1e-8).Last, historical.Clock.Review!.Anchor!.Value),
                    new(main.Motion.Seed.Distance, Frame.LapMeters + bend, Frame.LapMeters + Half44,
                        Frame.LapMeters + Half44 + .53 * bend, Frame.LapMeters + Half44 + bend, Frame.LapMeters + Half44 + bend + 22)),
                RollingLap(2), RollingLap(3)
            };
            var target = new[] { 78d, 82, 85, 88, 90 };
            var peak = new[] { 102d, 106, 111, 116, 121 };
            var paired = starts.SelectMany((source, i) => new[] { Guidance48.Legacy, Guidance48.CoastOnly }.Select(mode =>
                (source, Candidate48($"whole-pair-{i}-{mode}", current, 0, current.Drive!.PeakKph, 78) with
                { Mode = mode, Guide = current })));
            cases = paired.Concat(from i in Enumerable.Range(0, 60) let source = starts[i % starts.Length] select
                (source, Candidate48($"whole-{i:00}", current, i + 71, peak[(i / 3) % 5], target[(i / 5) % 5]))).ToArray();

            SearchSeed48 RollingLap(int lap)
            {
                double station = lap * Frame.LapMeters + .48 * bend;
                int i = reviews.First(n => f.Distances[n] >= station);
                return PreEntry48(lab, root, autonomous, i, $"autonomous lap {lap + 1}", Speed38(f.Steps[i].After, g));
            }
        }
        string directory = Path.Combine(output, stage + "-tapes");
        Directory.CreateDirectory(directory);
        var results = cases.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var (seed, policy) = job;
            string path = Path.Combine(directory, policy.Id + ".json.gz");
            if (File.Exists(path)) return Read199<TrialArchive48>(path).Trial;
            var run = Run48(lab, g, basis, seed.Start, policy, envelope, seed.Window.Finish);
            var trial = Capture48(lab, g, seed, policy, run);
            Save(path, trial, true);
            Console.WriteLine($"{policy.Id}: {trial.Trial.Metrics.End:F2} m, peak {trial.Trial.Metrics.PeakKph:F2}, {trial.Trial.Metrics.Stop}");
            return trial.Trial;
        }).ToArray();
        Save(Path.Combine(output, stage + ".json"), new Stage48(stage, results));

        var promoted = results.Where(x => x.Metrics.Completed).GroupBy(x => x.Source)
            .Select(group => group.MinBy(t => t.Metrics.Seconds)!).Take(10).ToList();
        var highest = results.Where(x => x.Metrics.Completed).MaxBy(x => x.Metrics.PeakKph);
        if (highest is not null && !promoted.Contains(highest)) promoted.Add(highest);
        var diagnostic = results.Where(x => !x.Metrics.Completed).MaxBy(x => x.Metrics.PeakKph);
        if (diagnostic is not null) promoted.Add(diagnostic);
        var receipts = promoted.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(trial =>
        {
            var original = Read199<TrialArchive48>(Path.Combine(directory, trial.Plan.Id + ".json.gz"));
            var exact = Replay48(lab, g, original.Tape, schedule: true);
            var accepted = new { Exact = true, original.Trial, original.Tape, Profile = ProfileLine47(lab, g, exact),
                Balance = Balance46(exact.Motion.Flight, g), original.Rejected,
                AcceptedStates = exact.Motion.Flight.Steps.Select((r, i) => new { r.After, Station = exact.Motion.Flight.Distances[i] }) };
            Save(Path.Combine(output, trial.Plan.Id + "-replay.json.gz"), accepted, true);
            return new { trial.Plan.Id, trial.Source, trial.Metrics.Completed, trial.Metrics.PeakKph, trial.Metrics.Seconds };
        }).ToArray();
        Save(Path.Combine(output, stage + "-promoted.json"), receipts);
    }

    private static TrialArchive48 Capture48(Lab38 lab, Geometry215 g, SearchSeed48 seed, Plan48 policy, CanonicalRun46 run)
    {
        var clock = seed.Start.Clock with { FinishMeters = seed.Window.Finish };
        var digest = Digest46(lab, g, clock, run);
        var t = new ScreenEntry48(policy, seed.Name, seed.ReachedPeak, seed.Start.Seed, seed.Window,
            Observe48(g, run, seed.Window), digest, run.ControllerCpu, run.IntegrationCpu);
        return new(t, new(policy.Id, seed.Start.Seed, clock, run.Motion.Tape, digest, run.Schedule,
            ControllerStop46(run)), DescribeRejection45(g, run.Rejected));
    }
}
