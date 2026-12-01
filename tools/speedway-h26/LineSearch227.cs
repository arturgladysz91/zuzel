namespace SpeedwayHandling;

internal static partial class Study191
{
    private static double Radical47(int n, int radix)
    {
        double result = 0;
        for (double place = 1d / radix; n > 0; place /= radix, n /= radix) result += (n % radix) * place;
        return result;
    }

    private static ArcLine47 Arc47(string family, int i, double bend)
    {
        double p(int radix) => Radical47(i + 1, radix);
        double entry = 8.5 + 1.65 * p(2), apex = 5.85 + 2.25 * p(3);
        double exit = 7.5 + 1.75 * p(5), slope = .025 + .080 * p(7);
        double point = family switch
        {
            "B" => .47 + .095 * p(11), "C" => .31 + .15 * p(11),
            "D" => .57 + .13 * p(11), _ => .32 + .38 * p(11)
        };
        double settle = family == "C" ? 5 + 9 * p(13) : 10 + 16 * p(13);
        double turnIn = 14 + 17 * p(17);
        return new(entry, apex, exit, point * bend, slope, settle, turnIn);
    }

    private static DrivePlan47 Drive47(int i, double peak = 105, int offset = 0) => new(
        new double[] { 40, 30, 20, 10, 0 }[(i + offset) % 5], peak, 74 + 20 * Radical47(i + 1, 3),
        3 + 16 * Radical47(i + 1, 5), 3 + 5.5 * Radical47(i + 1, 7), 3 + 6 * Radical47(i + 1, 11),
        .085 * Radical47(i + 1, 13), .13 * Radical47(i + 1, 17));

    private static Proposal47[] Propose47(Lab38 lab, string stage, Trial47[] previous)
    {
        if (stage == "screen")
        {
            var families = from family in new[] { "B", "C", "D", "E" }
                           from n in Enumerable.Range(0, 15)
                           let i = n + 21 * (family[0] - 'B')
                           let first = Arc47(family, i, lab.Bend.Length)
                           let second = family == "E" ? Arc47(family, 113 + 3 * n, lab.Bend.Length) : first
                           let drive = n % 3 == 0 ? null : Drive47(i, 96 + 18 * Radical47(i + 1, 19))
                           select new Proposal47($"{family}-{n + 1:00}", new(family, first, second), drive,
                               5 * (Radical47(i + 1, 29) - .5), 4 * (Radical47(i + 1, 31) - .5));
            var controls = Enumerable.Range(0, 5).Select(i => new Proposal47($"A-drive-{i}", null,
                Drive47(i, 108) with { NextEntryKph = 83, Preparation = 8, Build = 5 }));
            return [new("A-frozen", null, null), .. controls, .. families];
        }

        var feasible = Rank47(previous).ToArray();
        if (feasible.Length == 0) throw new InvalidOperationException("Complete the earlier focused stage first.");
        var familyLeaders = feasible.GroupBy(x => x.Proposal.Line?.Family ?? "A").Select(x => x.First()).ToArray();
        var bases = feasible.Where(x => x.Complete).Take(8).ToArray();
        if (bases.Length == 0) bases = feasible.Take(8).ToArray();
        if (stage == "reserve")
        {
            double[] onsets = [-8, -4, 0, 5, 10, 15, -12, 0, 10, 20];
            return (from peak in new[] { 100, 105, 110, 115, 120 }
                    from i in Enumerable.Range(0, 10)
                    let seed = bases[(i + peak / 5) % bases.Length].Proposal
                    let drive = new DrivePlan47(onsets[i], peak, 75 + 2.8 * (i % 5), 3 + 2.3 * (i % 6),
                        1.6 + .32 * i, 4 + i % 4, .024 + .006 * i, .06, UseMeasuredReserve: true)
                    select seed with { Id = $"reserve-{peak}-{i + 1:00}", Drive = drive }).ToArray();
        }
        if (stage == "pace")
        {
            return (from peak in new[] { 100, 105, 110, 115, 120 }
                    from i in Enumerable.Range(0, 10)
                    let seed = bases[i % bases.Length].Proposal
                    let serial = i + peak
                    let drive = Drive47(serial, peak) with { NextEntryKph = 77 + 3 * (i % 6),
                        Preparation = 2 + 2 * i, Coast = 3.2 + .55 * i }
                    select seed with { Id = $"pace-{peak}-{i + 1:00}", Drive = drive }).ToArray();
        }
        return Enumerable.Range(0, 55).Select(i =>
        {
            if (i == 0) return new("refine-baseline", null, null);
            Proposal47 seed = familyLeaders[(i - 1) % familyLeaders.Length].Proposal;
            double shift(int radix, double width) => width * (2 * Radical47(i + 13, radix) - 1);
            ArcLine47 Perturb(ArcLine47 arc, int radix) => arc with
            {
                Entry = Math.Clamp(arc.Entry + shift(radix, .75), 7.2, 10.5),
                Apex = Math.Clamp(arc.Apex + shift(radix + 2, .70), 4.9, 8.8),
                Exit = Math.Clamp(arc.Exit + shift(radix + 4, .75), 6.5, 9.9),
                ApexAt = Math.Clamp(arc.ApexAt + shift(radix + 6, 8), 27, 73),
                ExitSlope = Math.Clamp(arc.ExitSlope + shift(radix + 8, .055), .005, .15),
                SettleAt = Math.Clamp(arc.SettleAt + shift(radix + 10, 6), 4, 27),
                TurnIn = Math.Clamp(arc.TurnIn + shift(radix + 12, 5), 13, 33)
            };
            LinePlan47? line = seed.Line is { } source ? source with { First = Perturb(source.First, 3),
                Second = Perturb(source.Second, source.Family == "E" ? 19 : 3) } : null;
            var drive = i % 3 == 0 ? null : Drive47(i + 9, 96 + 17 * Radical47(i + 9, 19)) with
                { Coast = 3.5 + 2.5 * Radical47(i + 9, 47), NextEntryKph = 79 + 9 * Radical47(i + 9, 53) };
            return seed with { Id = $"refine-{i + 1:00}", Line = line, Drive = drive,
                Preview = seed.Preview + shift(37, 2.0), Damping = seed.Damping + shift(41, 1.8),
                Adoption = line is null ? 1 : .16 + .57 * Radical47(i + 11, 43), Lead = shift(59, 8) };
        }).ToArray();
    }

    private static IOrderedEnumerable<Trial47> Rank47(IEnumerable<Trial47> trials) => trials
        .OrderByDescending(x => x.Complete).ThenBy(x => x.Complete ? x.ApexSeconds : null)
        .ThenByDescending(x => x.End).ThenBy(x => x.CompleteSeconds).ThenBy(x => x.Proposal.Id, StringComparer.Ordinal);

    private static Screen47 ScreenInput47(string output, string stage) =>
        ReadPlain214<Screen47>(Path.Combine(output, $"{stage}-trials.json"));

    private static (double Start, double Apex, double Exit, double Next, double NextExit, double Finish) Horizon47(Lab38 lab)
    {
        double lap = Frame.LapMeters;
        double apex = .53 * lab.Bend.Length;
        return (lap + apex, lap + Half44 + apex, lap + lab.Bend.Length, lap + Half44,
            lap + Half44 + lab.Bend.Length, lap + Half44 + lab.Bend.Length + 22);
    }

    private static void SearchLine47(Lab38 lab, Geometry215 g, Plan45 baseline, string output, string stage, string[] arguments)
    {
        var evidence = Read199<Evidence39>(ArchivePath47(lab));
        var archive = ArchiveClock47(lab);
        var h = Horizon47(lab);
        bool apexStart = stage is "screen" or "reserve";
        var start = HistoricalStart47(lab, g, evidence, archive, apexStart ? h.Start : Frame.LapMeters - 19);
        Trial47[] previous = stage switch
        {
            "screen" => [], "refine" or "reserve" => ScreenInput47(output, "screen").Results,
            _ => ScreenInput47(output, "refine").Results
        };
        var filter = arguments.ToHashSet(StringComparer.Ordinal);
        var candidates = Propose47(lab, stage, previous).Where(p => filter.Count == 0 || filter.Contains(p.Id)).ToArray();
        if (candidates.Length == 0) throw new ArgumentException("No matching proposal IDs.");
        string cache = Path.Combine(output, "trials");
        Directory.CreateDirectory(cache);
        var results = candidates.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(proposal =>
        {
            string path = Path.Combine(cache, proposal.Id + ".json");
            if (File.Exists(path))
            {
                var existing = ReadPlain214<Trial47>(path);
                if (existing.Proposal != proposal || existing.Start != start.Seed.Distance)
                    throw new InvalidOperationException("Cached proposal uses a different line or seed.");
                return existing;
            }
            var run = RunLine47(lab, g, baseline, start, proposal, h.Finish);
            var trial = ScoreLine47(g, run, proposal, start.Seed.Distance, h.Apex, h.Exit, h.Next, h.NextExit, h.Finish,
                firstApex: apexStart ? null : h.Start);
            Save(path, trial);
            if (trial.Complete || trial.PeakKph is >= 100)
                Save(Path.Combine(cache, proposal.Id + "-commands.json.gz"), new
                { run.Motion.Seed, run.Motion.Tape, Clock = start.Clock with { FinishMeters = h.Finish },
                    ControllerStop = ControllerStop46(run), run.Schedule, run.Motion.Flight.Final, run.Motion.Flight.Stop }, true);
            Console.WriteLine($"{proposal.Id}: {trial.End:F2} m {trial.Stop}, peak {trial.PeakKph:F2}, apex {trial.ApexSeconds:F3}");
            return trial;
        }).ToArray();
        string aggregate = filter.Count == 0 ? stage : $"{stage}-subset";
        Save(Path.Combine(output, $"{aggregate}-trials.json"), new Screen47(stage, h.Apex, h.Exit, h.Next, h.Finish, results));
    }

    private static Witness47 WitnessLine47(Lab38 lab, Geometry215 g, Plan45 baseline, Start47 start,
        Proposal47 proposal, double apex, double exit, double next, double nextExit, double finish,
        bool confirm, Action<PaceAudit45>? observe = null, double? firstApex = null)
    {
        var run = RunLine47(lab, g, baseline, start, proposal, finish, observe);
        var trial = ScoreLine47(g, run, proposal, start.Seed.Distance, apex, exit, next, nextExit, finish, firstApex);
        var clock = start.Clock with { FinishMeters = finish };
        var input = new ReferenceTape46(proposal.Id, start.Seed, run.Motion.Tape, clock.RawEnd!.Value, finish, "H46 reached state");
        var digest = Digest46(lab, g, clock, run);
        var replay = confirm ? ReplayCanonical46(lab, g, input, clock, controllerStop: ControllerStop46(run)) : null;
        bool? equal = replay is null ? null : SameMotion46(digest, Digest46(lab, g, clock, replay));
        return new(trial, ProfileLine47(lab, g, run), run.Decisions, start.Seed, run.Motion.Tape, clock, run.Schedule,
            digest, equal, DescribeRejection45(g, run.Rejected));
    }

    private static void Factorial47(Lab38 lab, Geometry215 g, Plan45 baseline, string output, string[] arguments)
    {
        bool apexOnly = arguments is ["apex"];
        var preliminary = ScreenInput47(output, "screen").Results;
        var previous = ScreenInput47(output, "refine").Results.Concat(ScreenInput47(output, "pace").Results).ToArray();
        var reserve = File.Exists(Path.Combine(output, "reserve-trials.json")) ? ScreenInput47(output, "reserve").Results : [];
        var evidence = Read199<Evidence39>(ArchivePath47(lab));
        var archive = ArchiveClock47(lab);
        var h = Horizon47(lab);
        var start = HistoricalStart47(lab, g, evidence, archive, apexOnly ? h.Start : Frame.LapMeters - 19);
        var improved = Rank47((apexOnly ? preliminary.Concat(reserve) : previous)
            .Where(x => x.Proposal.Line is not null)).First().Proposal;
        var drive = Rank47((apexOnly ? reserve.Concat(previous) : previous)
            .Where(x => x.Proposal.Drive is not null)).First().Proposal.Drive!;
        var cases = new[] { new Proposal47("original-line-original-drive", null, null),
            new("original-line-independent-drive", null, drive),
            new("improved-line-original-drive", improved.Line, null, Adoption: improved.Adoption),
            new("improved-line-independent-drive", improved.Line, drive, Adoption: improved.Adoption) };
        var limits = Enum.GetValues<Limit45>().Where(x => x != Limit45.None)
            .Select(x => new Proposal47("ablation-" + x.ToString().ToLowerInvariant(), null, null, Ablation: x))
            .Concat([new("ablation-roll-recovery", null, null, ReleaseRecoveryDrive: true),
                new("preparation-earlier", null, null, Lead: 9), new("preparation-later", null, null, Lead: -9)]);
        var times = Enumerable.Range(0, 5).Select(i => improved with { Id = "onset-" + (40 - 10 * i),
            Drive = drive with { Onset = 40 - 10 * i } });
        var family = Rank47(previous).GroupBy(t => t.Proposal.Line?.Family ?? "A").Select(group =>
            group.First().Proposal with { Id = "family-" + group.Key });
        var fastest = Rank47(previous).First().Proposal with { Id = "selected-fastest" };
        var highest = previous.Where(t => t.Complete).OrderByDescending(t => t.PeakKph).FirstOrDefault();
        var selections = highest is null ? new[] { fastest } : [fastest, highest.Proposal with { Id = "selected-highest-peak" }];
        var comparisons = apexOnly ? cases.Concat(times) : cases.Concat(limits).Concat(times).Concat(family).Concat(selections);
        string prefix = apexOnly ? "apex-" : "";
        var witnesses = comparisons
            .AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(p =>
        {
            var audit = new List<PaceAudit45>();
            var w = WitnessLine47(lab, g, baseline, start, p, h.Apex, h.Exit, h.Next, h.NextExit, h.Finish,
                confirm: cases.Contains(p) || selections.Contains(p), audit.Add, apexOnly ? null : h.Start);
            Save(Path.Combine(output, prefix + p.Id + ".json.gz"), new { Witness = w, Audit = audit }, true);
            return new { w.Trial, w.ReplayEqual };
        }).ToArray();
        Save(Path.Combine(output, apexOnly ? "factorial-apex.json" : "factorial.json"),
            new { h.Start, h.Exit, h.Apex, h.Next, h.Finish, improved, drive, Cases = witnesses });
        if (!apexOnly) Cohorts47(lab, g, baseline, output);
    }

    private static void WitnessTrials47(Lab38 lab, Geometry215 g, Plan45 baseline, string output, string[] names)
    {
        if (names.Length == 0) throw new ArgumentException("Provide selected proposal IDs.");
        var archive = ArchiveClock47(lab);
        var evidence = Read199<Evidence39>(ArchivePath47(lab));
        var h = Horizon47(lab);
        names.AsParallel().WithDegreeOfParallelism(5).ForAll(name =>
        {
            var original = ReadPlain214<Trial47>(Path.Combine(output, "trials", name + ".json"));
            var start = HistoricalStart47(lab, g, evidence, archive, original.Start - 1e-8);
            var w = WitnessLine47(lab, g, baseline, start, original.Proposal, h.Apex, h.Exit, h.Next, h.NextExit,
                h.Finish, confirm: true, firstApex: original.Start < h.Start ? h.Start : null);
            if (w.ReplayEqual != true || w.Trial.End != original.End || w.Trial.PeakKph != original.PeakKph)
                throw new InvalidOperationException($"Selected proposal {name} did not reproduce.");
            Save(Path.Combine(output, "witness-" + name + ".json.gz"), w, true);
        });
    }

    private static void Autonomy47(Lab38 lab, Geometry215 g, Plan45 baseline, string output, string[] arguments)
    {
        bool baselineOnly = arguments is ["baseline"];
        Proposal47 original = new("autonomous-A225", null, null);
        Proposal47[] policies = [original];
        if (!baselineOnly)
        {
            var trials = ScreenInput47(output, "refine").Results.Concat(ScreenInput47(output, "pace").Results).ToArray();
            var startPolicy = File.Exists(Path.Combine(output, "opening-trials.json")) ?
                Rank47(ScreenInput47(output, "opening").Results).First().Proposal.Opening : null;
            var apexTrials = ScreenInput47(output, "screen").Results.AsEnumerable();
            if (File.Exists(Path.Combine(output, "reserve-trials.json")))
                apexTrials = apexTrials.Concat(ScreenInput47(output, "reserve").Results);
            var screen = Rank47(apexTrials.Where(x => x.Complete)).FirstOrDefault();
            var ranked = Rank47(trials.Where(x => x.Complete)).Take(2).Concat(screen is null ? [] : [screen]).ToArray();
            policies = [original, .. ranked.Select(x => x.Proposal with { Id = "autonomous-" + x.Proposal.Id,
                Opening = startPolicy })];
        }
        double finish = Four45;
        var start = RollingStart47(lab, g, finish);
        var (seed, _, clock, _, _) = start;
        double until = clock.RawEnd!.Value;
        var result = policies.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(proposal =>
        {
            var run = RunLine47(lab, g, baseline, start, proposal, finish);
            var f = run.Motion.Flight;
            var root = new ReferenceTape46(proposal.Id, seed, run.Motion.Tape, until, finish, "autonomous from rolling equilibrium");
            var replay = ReplayCanonical46(lab, g, root, clock, controllerStop: ControllerStop46(run));
            var live = Digest46(lab, g, clock, run);
            var reproduced = Digest46(lab, g, clock, replay);
            bool exact = SameMotion46(live, reproduced);
            bool complete = exact && f.Final.Distance >= finish;
            if (complete)
            {
                WriteEvidence39(lab, output, proposal.Id + "-four", g, seed, run.Motion.Tape, f);
                Save(Path.Combine(output, proposal.Id + "-process-input.json.gz"),
                    new ProcessInput46(root, clock, live, run.Schedule), true);
            }
            var laps = Enumerable.Range(0, Math.Clamp((int)Math.Floor(f.Final.Distance / Frame.LapMeters), 0, 4))
                .Select(n => Lap44(lab, g, run.Motion, n)).ToArray();
            var receipt = new { proposal, Clock = clock, Seed = seed, ArchivedCommands = 0, QueueAtStart = start.Queue,
                Complete = complete, Exact = exact, Live = live, Replayed = reproduced, Profile = ProfileLine47(lab, g, run),
                run.Motion.Tape, run.Schedule, run.Decisions, run.ControllerCpu, run.IntegrationCpu, Laps = laps,
                Rejected = DescribeRejection45(g, run.Rejected), ControllerStop = ControllerStop46(run) };
            string key = baselineOnly ? proposal.Id + "-opening" : proposal.Id;
            Save(Path.Combine(output, key + ".json.gz"), receipt, true);
            return new { proposal, Complete = complete, Exact = exact, Live = live, Laps = laps, ArchivedCommands = 0 };
        }).ToArray();
        Save(Path.Combine(output, baselineOnly ? "autonomy-opening.json" : "autonomy.json"),
            new { Base = Base47, NativeWorlds = 0, StartingEquilibriumSpeedKph = Speed38(seed.State, g), Cases = result });
    }

    private static Start47 RollingStart47(Lab38 lab, Geometry215 g, double finish)
    {
        double launchStation = -PreparationStart37;
        var archive = ArchiveClock47(lab);
        var equilibrium = SteadyCircle215(lab.Engine(g), g, lab.Fixture.Rest(g, NominalSupport216),
            40 / 3.6, 0, archive.Reference.Seed.State.Time, lab.Fixture.Ratio, balanceRider: true);
        if (equilibrium.Residual > .005) throw new InvalidOperationException("Rolling start is not a physical equilibrium.");
        var seed = new Checkpoint38(Place36(equilibrium.State, lab.Bend.Entry + launchStation, 8.2), launchStation);
        double until = seed.State.Time + 105;
        var clock = new ClockPlan46(Clock46.Tick(seed.State.Time), Clock46.StockTicks, Clock46.Tick(until), finish,
            true, new([], seed.State.Time), until);
        return new(seed, [], clock, null, seed.State.Time);
    }

    private static void OpeningScreen47(Lab38 lab, Geometry215 g, Plan45 baseline, string output)
    {
        double exit = lab.Bend.Length, nextExit = Half44 + exit, apex = Half44 + .53 * exit, finish = nextExit + 22;
        var start = RollingStart47(lab, g, finish);
        string cache = Path.Combine(output, "trials");
        Directory.CreateDirectory(cache);
        var results = Enumerable.Range(0, 50).AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(i =>
        {
            double sample(int radix) => Radical47(i + 1, radix);
            var opening = new Opening47(71 + 17 * sample(2), 5.5 + 2.9 * sample(3), .89 + .12 * sample(5),
                .32 * sample(7), 12 + 10 * sample(11), 24 + 14 * sample(13), finish);
            var proposal = new Proposal47($"opening-{i + 1:00}", null, null, Damping: 3 * (sample(17) - .5), Opening: opening);
            string path = Path.Combine(cache, proposal.Id + ".json");
            if (File.Exists(path)) return ReadPlain214<Trial47>(path);
            var run = RunLine47(lab, g, baseline, start, proposal, finish);
            var trial = ScoreLine47(g, run, proposal, start.Seed.Distance, apex, exit, Half44, nextExit, finish);
            Save(path, trial);
            Console.WriteLine($"{proposal.Id}: {trial.End:F2} m {trial.Stop}");
            return trial;
        }).ToArray();
        Save(Path.Combine(output, "opening-trials.json"), new Screen47("opening", apex, exit, Half44, finish, results));
    }
}
