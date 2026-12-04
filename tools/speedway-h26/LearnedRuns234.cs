using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static Library234 ReadLibrary234(string folder) =>
        Read199<Library234>(Path.Combine(folder, "library.json.gz"));

    private static Receipt234 Save234(Lab38 lab, Geometry215 g, string output, string name, string mode,
        Start47 start, Live234 live, double finish, Skill234 skill, bool profile = true)
    {
        var clock = start.Clock with { FinishMeters = finish };
        var tape = Capture229(lab, g, name, clock, live.Run);
        var replay = Replay48(lab, g, tape);
        var digest = Digest46(lab, g, clock, replay);
        var f = live.Run.Motion.Flight;
        bool full = f.Final.Distance >= finish;
        int n = Math.Clamp((int)Math.Floor(f.Final.Distance / Frame.LapMeters), 0, 4);
        var laps = Enumerable.Range(0, n).Select(i => Lap44(lab, g, live.Run.Motion, i)).ToArray();
        double? time = n == 4 && full ? AtPhase43(lab, g, live.Run.Motion, 4 * Frame.LapMeters).Time -
            AtPhase43(lab, g, live.Run.Motion, 0).Time : null;
        var decisions = live.Decisions;
        var row = new Receipt234(name, mode, skill, full, f.Final.Distance, f.Stop, time, laps, live.Cost,
            Timing234(live.Run.Decisions), decisions.Count(d => d.IssuedLibrary),
            decisions.Count(d => d.Primary is "outside learned domain" or "inverse outside settled straight"),
            decisions.Count(d => d.Primary is not ("outside learned domain" or "verified interval" or "inverse outside settled straight")),
            decisions.Count(d => !d.IssuedLibrary), decisions.Sum(d => d.ProbeSteps), digest,
            SameMotion46(tape.Expected, digest));
        if (profile)
            Save(Path.Combine(output, name + ".json.gz"), new { Receipt = row, Tape = tape, CommandOnly = true,
                Reviews = live.Run.Decisions, StudyReviews = decisions, Profile = ProfileLine47(lab, g, replay, 18),
                Rejected = DescribeRejection45(g, live.Run.Rejected), Balance = Balance46(f, g) }, true);
        Console.WriteLine($"{name}: {f.Final.Distance:F2} m, {f.Stop}, {row.Library} library, {row.Fallback} inverse, {row.Timing.Missed50} late");
        return row;
    }

    private static void Benchmark234(Lab38 lab, string output, string libraryPath, bool guarded = false)
    {
        var library = ReadLibrary234(libraryPath);
        var policy = new Policy234(library);
        var g = Carrier234(lab);
        var start = Start234(lab, g);
        var basis = Basis233(lab);
        var modes = guarded ? new[] { "A", "H", "H" } : ["A", "B", "C", "B", "C"];
        var warmed = start with { Clock = End229(start.Clock, start.Seed.State.Time + .35) };
        foreach (var m in modes.Distinct()) _ = Run234(lab, g, basis, warmed, policy, m, Four45, Expert234, Neutral234);
        var measured = modes.Select((mode, i) => (mode, name: $"{mode}-{i + 1}")).Select(k =>
            (k.mode, k.name, Live: Run234(lab, g, basis, start, policy, k.mode, Four45, Expert234, Neutral234))).ToArray();
        var rows = measured.Select(k => Save234(lab, g, output, k.name, k.mode, start, k.Live, Four45, Expert234)).ToArray();
        var reference = Tape234(Source234(lab, "runtime/C-runtime.json.gz"));
        var candidate = rows.Where(x => x.Mode != "A").OrderByDescending(x => x.Full).ThenByDescending(x => x.Full ? 0 : x.End)
            .ThenBy(x => x.FourLapSeconds).ThenBy(x => x.Cost.Wall).First().Mode;
        Save(Path.Combine(output, "benchmark.json"), new { Base234, Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            Workers = 1, ReactionSeconds216, Offline = library.OfflineSeconds, Candidate = candidate,
            ReferenceExact = SameMotion46(reference.Expected, rows[0].Digest), Runs = rows });
    }

    private sealed record HeldPlan234(string Policy, Held233[] Fresh, Skill234[] Skills, double[] MatchedSpeed, double[] MatchedOffset);

    private static void HeldStudy234(Lab38 lab, string output, string libraryPath)
    {
        var policy = new Policy234(ReadLibrary234(libraryPath));
        var mode = BenchmarkMode234(output);
        var fresh = Enumerable.Range(mode == "H" ? 51 : 31, 20).Select(i => new Held233($"fresh-{i - 30:00}",
            1.65 * (Radical47(i, 2) - .5), .58 * (Radical47(i, 3) - .5),
            10 * (Radical47(i, 5) - .5), i % 4 == 0 ? .045 : 0, 1)).ToArray();
        Skill234[] skills =
        [
            Expert234, new("club", .90, -.45, .066, .85, .85, .12, 1.06),
            new("developing", .77, -1.05, .084, .68, .68, .25, 1.15)
        ];
        double[] speeds = [-.52, .12, .70], offsets = [.12, -.18, .24];
        var freeze = new HeldPlan234(mode, fresh, skills, speeds, offsets);
        Save(Path.Combine(output, "freeze.json"), freeze);
        var basis = Basis233(lab);
        var work = fresh.Select(h => (h.Name, h.SpeedDelta, h.LaneDelta, h.RiderMassDelta, h.Soil, Skill: Expert234))
            .Concat(from ix in Enumerable.Range(0, speeds.Length) from skill in skills
                    select ($"skill-{ix + 1}-{skill.Name}", speeds[ix], offsets[ix], 0d, 0d, skill));
        var rows = work.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(w =>
        {
            var (name, speed, offset, mass, soil, skill) = w;
            var g = Carrier234(lab, mass, soil);
            var start = Seed233(lab, g, speed, offset);
            var live = Run234(lab, g, basis, start, policy, mode, Four45, skill, Neutral234);
            return Save234(lab, g, output, name, mode, start, live, Four45, skill);
        }).ToArray();
        Save(Path.Combine(output, "held.json"), new { Freeze = freeze, Runs = rows });
    }

    private static string BenchmarkMode234(string output)
    {
        string filename = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, "benchmark", "benchmark.json");
        return ReadPlain214<System.Text.Json.JsonElement>(filename).GetProperty("Candidate").GetString()!;
    }

    private static void Multi234(Lab38 lab, string output, string libraryPath)
    {
        var policy = new Policy234(ReadLibrary234(libraryPath));
        string selected = BenchmarkMode234(output);
        var basis = Basis233(lab);
        var roots = Enumerable.Range(0, 4).Select(i => (.08 * (i - 1.5), .025 * (i - 1.5))).ToArray();
        var jobs = new[] { ("A", 4, 4), (selected, 1, 1), (selected, 4, 1), (selected, 4, 4) }.Select(batch =>
        {
            using var process = Process.GetCurrentProcess();
            var cpu = process.TotalProcessorTime;
            var watch = Stopwatch.StartNew();
            var range = Enumerable.Range(0, batch.Item2).ToArray();
            var result = batch.Item3 == 1 ? range.Select(One).ToArray() : range.AsParallel().AsOrdered()
                .WithDegreeOfParallelism(batch.Item3).Select(One).ToArray();
            double wall = watch.Elapsed.TotalSeconds;
            double processCpu = (process.TotalProcessorTime - cpu).TotalSeconds;
            // Command-only verification is outside the measured job. Replaying several
            // complete riders concurrently keeps receipt generation separate from live throughput.
            var rows = Enumerable.Range(0, result.Length).AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(i =>
            {
                var r = result[i];
                return Save234(lab, r.g, output, $"{batch.Item1}-{batch.Item2}-{batch.Item3}-{i}",
                    batch.Item1, r.start, r.run, Four45, Expert234, profile: false);
            }).ToArray();
            return new { Mode = batch.Item1, Riders = batch.Item2, Workers = batch.Item3, WallSeconds = wall,
                ProcessCpuSeconds = processCpu, Runs = rows };

            (Geometry215 g, Start47 start, Live234 run) One(int i)
            {
                var g = Carrier234(lab);
                var start = Seed233(lab, g, roots[i].Item1, roots[i].Item2);
                return (g, start, Run234(lab, g, basis, start, policy, batch.Item1, Four45, Expert234, Neutral234));
            }
        }).ToArray();
        Save(Path.Combine(output, "multi.json"), new { SharedWorld = false, LiveControllers = true, Selected = selected,
            SameMotion = jobs[2].Runs.Zip(jobs[3].Runs).All(pair => SameMotion46(pair.First.Digest, pair.Second.Digest)),
            Jobs = jobs });
    }

    private static void Sport234(Lab38 lab, string output, string libraryPath, string mode = "C", bool anchored = false)
    {
        var library = ReadLibrary234(libraryPath);
        var policy = new Policy234(library);
        var g = Carrier234(lab);
        var guide = Basis233(lab);
        var trainingTape = Tape234(Source234(lab, "runtime/C-runtime.json.gz"));
        var prefix = Replay48(lab, g, trainingTape);
        var window = Original229(lab, "recovery", "recovery-21").Trial.Window;
        double fork = window.Exit - 45;
        var eligible = Reviews48(prefix, trainingTape.Clock).ToArray();
        int ix = eligible.MinBy(i => Math.Abs(prefix.Motion.Flight.Distances[i] - fork));
        var root = AtReview48(prefix, trainingTape.Clock, ix);
        var first = window with { Start = root.Seed.Distance };
        var trials = Search(anchored ? "anchored" : "discovery", null);
        if (anchored)
        {
            var clock = End229(root.Clock, root.Seed.State.Time + 32, first.Finish);
            var baseline = Run234(lab, g, guide, root with { Clock = clock }, policy, "H", first.Finish, Expert234, Neutral234);
            var marker = Observe48(g, baseline.Run, first);
            var tape = Capture229(lab, g, "matched-neutral", clock, baseline.Run);
            Save(Path.Combine(output, "matched-neutral.json.gz"), new { Tape = tape, Metrics = marker,
                Profile = ProfileLine47(lab, g, baseline.Run, 12) }, true);
            Save(Path.Combine(output, "anchored.json"), new { Root = root.Seed, First = first, Control = marker,
                Trials = trials, Unique = trials.Select(t => t.Commands).Distinct().Count() });
            return;
        }
        var completions = trials.Where(x => x.First.Completed).OrderBy(x => x.First.Seconds).Take(6).ToArray();
        var seeds = completions.Length > 0 ? completions : trials.OrderByDescending(x => x.First.End).Take(6).ToArray();
        var refined = Search("recourse", seeds);
        var selected = trials.Concat(refined).Where(x => x.First.Completed)
            .OrderBy(x => x.First.Seconds).DefaultIfEmpty().First();
        if (selected is not null)
        {
            var rolling = Start234(lab, g);
            var whole = Run234(lab, g, guide, rolling, policy, mode, Four45, Expert234, selected.Tune with { StartAt = 300 });
            Save234(lab, g, output, "selected-autonomous", mode, rolling, whole, Four45, Expert234);
        }
        Save(Path.Combine(output, "sport.json"), new { root.Seed, First = first, Discovery = trials, Refined = refined,
            Selected = selected, DiscoveryUnique = trials.Select(t => t.Commands).Distinct().Count(),
            RefinedUnique = refined.Select(t => t.Commands).Distinct().Count() });

        SportRow234[] Search(string stage, SportRow234[]? parent) =>
            Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(i =>
            {
                var plant = Carrier234(lab);
                double U(int radix) => Radical47(i + 1, radix);
                var original = parent is null ? new Tune234(.1 + .68 * U(2), 8 + 31 * U(3), .13 + .51 * U(5),
                    8 + 22 * U(7), -.08 + .27 * U(11), -.05 + .15 * U(13), .7 + .75 * U(17),
                    .02 + .25 * U(19), root.Seed.Distance, true) : parent[i % parent.Length].Tune;
                var tune = parent is null ? original : original with
                {
                    ReleaseLead = original.ReleaseLead + 14 * (U(2) - .5),
                    EarlyMeters = original.EarlyMeters + 20 * (U(3) - .5),
                    Forward = original.Forward + .09 * (U(5) - .5),
                    SlideDrive = original.SlideDrive + .24 * (U(7) - .5),
                    DriveGain = original.DriveGain + .17 * (U(11) - .5),
                    Exit = original.Exit + .25 * (U(13) - .5),
                    RollGain = original.RollGain + .4 * (U(17) - .5)
                };
                if (anchored)
                    tune = tune with { Strength = .015 + .36 * U(23) };
                int linked = stage == "recourse" && i >= 44 ? (i >= 56 ? 4 : 2) : 1;
                var windows = Enumerable.Range(0, linked).Select(j => j == 0 ? first : Shift231(first, j)).ToArray();
                double finish = windows[^1].Finish;
                var at = root with { Clock = End229(root.Clock, root.Seed.State.Time + 46, finish) };
                var live = Run234(lab, plant, guide, at, policy, mode, finish, Expert234, tune);
                var flow = live.Run;
                string name = $"{stage}-{i:00}";
                var tape = Capture229(lab, plant, name, at.Clock, flow);
                var replay = Replay48(lab, plant, tape);
                var metrics = windows.Select(w => Observe48(plant, replay, w)).ToArray();
                var row = new SportRow234(name, tune, parent is null ? null : parent[i % parent.Length].Name,
                    metrics[0] with { Stop = flow.Motion.Flight.Stop }, metrics, Corridor234(lab, plant, replay, first),
                    Hash46(tape.Tape.Skip(at.Queue.Length)), SameMotion46(tape.Expected, Digest46(lab, plant, tape.Clock, replay)));
                Save(Path.Combine(output, name + ".json.gz"), new { row, Tape = tape, CommandOnly = true, live.Decisions,
                    Profile = ProfileLine47(lab, plant, replay, 18), Rejected = DescribeRejection45(plant, flow.Rejected) }, true);
                Console.WriteLine($"{name} {row.First.PeakKph:F2} km/h at peak, {row.First.End:F1} m");
                return row;
            }).ToArray();
    }

    private static void AnchoredOnline234(Lab38 lab, string output, string libraryPath, string localResults)
    {
        var training = ReadPlain214<System.Text.Json.JsonElement>(localResults);
        var candidates = System.Text.Json.JsonSerializer.Deserialize<SportRow234[]>(training.GetProperty("Trials"), Json)!;
        var best = candidates.Where(r => r.First.Completed).OrderBy(r => r.First.Seconds).FirstOrDefault();
        if (best is null)
        {
            Save(Path.Combine(output, "online.json"), new { Attempted = false, Reason = "No complete anchored maneuver" });
            return;
        }
        var g = Carrier234(lab);
        var start = Start234(lab, g);
        var controller = new Policy234(ReadLibrary234(libraryPath));
        var live = Run234(lab, g, Basis233(lab), start, controller, "H", Four45, Expert234,
            best.Tune with { StartAt = OpeningEnd234 });
        var proof = Save234(lab, g, output, "anchored-online", "H", start, live, Four45, Expert234);
        Save(Path.Combine(output, "online.json"), new { Attempted = true, Source = best, Result = proof });
    }

    private sealed record SportRow234(string Name, Tune234 Tune, string? Parent, Metrics48 First, Metrics48[] Windows,
        CorridorReceipt234 Corridor, string Commands, bool Exact);
    private sealed record CorridorReceipt234(double TotalMeters, double LongestMeters, double? MinimumSweptOuter, int Corrections);
    private static CorridorReceipt234 Corridor234(Lab38 lab, Geometry215 g, CanonicalRun46 run, Window48 w)
    {
        var f = run.Motion.Flight;
        double total = 0, longest = 0, consecutive = 0, min = double.PositiveInfinity;
        double? last = null;
        int corrections = 0;
        for (int i = 0; i < f.Steps.Length; i++)
        {
            var row = f.Steps[i];
            if (f.Distances[i] < w.Exit || f.Distances[i] > w.Entry) continue;
            var s = row.After;
            var road = lab.Course.Mark(s, g).Road;
            double outer = Outer231(lab, g, s);
            double swept = Math.Min(outer, last ?? Outer231(lab, g, row.Before)) -
                H36Footprint.TransportBound(g, row) * .5;
            last = outer;
            double directed = Outward231(s, g, road.Heading);
            double along = (Speed38(s, g) - Speed38(row.Before, g)) / (3.6 * row.Plan.Duration);
            double rate = RollRate36(s, g.Motion(s).BodyRate);
            if (Math.Abs(row.Forces.SteerRate) > .5 && Math.Abs(directed) > 1) corrections++;
            bool useful = outer <= 1.55 && swept >= .50 && Math.Abs(directed) < .75 && row.Forces.Front.Normal > 175 &&
                Math.Abs(rate) < .7 && along > .5 && road.OffsetMeters >= .81 * (Frame.PhysicalWidthMeters(road) - 1);
            if (!useful) { consecutive = 0; continue; }
            double d = (row.After.Center - row.Before.Center).Plane.Norm;
            min = Math.Min(min, swept);
            total += d;
            consecutive += d;
            longest = Math.Max(longest, consecutive);
        }
        return new(total, longest, double.IsFinite(min) ? min : null, corrections);
    }
}
