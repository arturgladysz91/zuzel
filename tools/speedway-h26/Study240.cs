using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using SharedWorldSpeedway;
using StateR = SpeedwayHandling.ReducedPlant236.State;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Root240(string Id, Checkpoint38 Source, StateR Initial, double Station, double Anchor,
        Activation215[] Prefix, ReducedPlant236.Variant237 Variant, double MassShift = 0);
    private sealed record Slide240(double Longest, double Accumulated, double HighDrive, double FullDrive);
    private sealed record Result240(string Id, Policy240 Policy, Summary236 Score, bool Qualified, double EndStation,
        double AcceptedSeconds, string Stop, double? Circuit4, double ActualInward50, double ActualInward95,
        double PeakStraight, int Reviews, Slide240 Slide, string Digest, string CommandDigest);
    private sealed record Race240(Result240 Row, ReducedRun236 Run, Decision240[] Decisions, GroundFailure239? Failure,
        Root240 Root, double Mesh, double Until, double Destination, Window48[] Windows, double?[] LapSeconds, double ProcessCpu);

    private static void Study240(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "baseline": Baseline240(lab, output); break;
            case "intervene": Intervene240(lab, output); break;
            case "campaign": Campaign240(lab, output, arguments.ElementAtOrDefault(1)); break;
            case "frontier" when arguments.Length == 2: Frontier240(lab, output, arguments[1]); break;
            case "race" when arguments.Length >= 2: Races240(lab, output, arguments[1], arguments.ElementAtOrDefault(2)); break;
            case "holdout" when arguments.Length == 2: Holdout240(lab, output, arguments[1]); break;
            case "wheelie": Wheelie240(lab, output); break;
            case "replay" when arguments.Length == 2: Replay240(lab, arguments[1]); break;
            default: throw new ArgumentException("Expected baseline, intervene, campaign, race <campaign-directory>, holdout <winner>, wheelie or replay <archive>.");
        }
    }

    private static string Prior240(Lab38 lab, string suffix) => Source46(lab, 239, suffix);

    private static (Root240 Root, Tune239 Tune) Seed240(Lab38 lab, string id)
    {
        string filename = id == "standing" ? "standing-coupled-three-axis-T12" : "rolling-C-coupled-three-axis-T12";
        var old = Read199<JsonElement>(Prior240(lab, "bend/" + filename + ".json.gz"));
        var r = old.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
        var pending = old.GetProperty("Pending").Deserialize<Activation215[]>(Json)!;
        var prefix = r.Commands.Take(r.Initial.Next).Concat(pending).ToArray();
        return (new(id, r.Source, r.Initial, r.Station, r.Anchor!.Value, prefix, r.Variant),
            old.GetProperty("Tune").Deserialize<Tune239>(Json)!);
    }

    private static AtlasCell240[] Atlas240(Lab38 lab) =>
        Read199<Trim239[]>(Prior240(lab, "equilibria/trim-coupled-three-axis.json.gz")).Where(q => q.Sustainable).Select(q =>
        {
            var s = q.State;
            var f = q.Balance;
            double v = q.Kph / 3.6;
            return new AtlasCell240(v, v * v / q.Radius, s.Roll, s.Rider.Y,
                Math.Atan2(s.Velocity.Y, s.Velocity.X), f.FrontN / (f.FrontN + f.RearN), q.Ground);
        }).ToArray();

    private static void Baseline240(Lab38 lab, string output)
    {
        var targets = new[] { "bend/standing-coupled-three-axis-T12.json.gz", "bend/rolling-C-coupled-three-axis-T12.json.gz",
            "bands/band-45.json.gz", "bands/band-50.json.gz", "bands/band-60.json.gz", "bands/band-70.json.gz",
            "progress/progress-standing-coupled-three-axis-0.005.json.gz", "progress/progress-standing-coupled-three-axis-0.010.json.gz",
            "progress/progress-standing-coupled-three-axis-0.020.json.gz" };
        var baseline = targets.Select(path =>
        {
            var old = Read199<JsonElement>(Prior240(lab, path));
            var receipt = old.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
            var model = Plant238(lab, Carrier234(lab), receipt.Variant);
            var x = RunReduced236(lab, model, receipt.Initial, receipt.Station, receipt.Commands, receipt.Mesh, receipt.Until,
                receipt.Finish, receipt.Anchor);
            if (x.Digest != receipt.Digest || x.MinimumBoundary != receipt.Boundary ||
                x.MinimumGround != receipt.Ground || x.End != old.GetProperty("End").Deserialize<StateR>(Json))
                throw new InvalidDataException("Archived baseline changed: " + path);
            return new { Path = path, receipt.Mesh, x.Digest, x.Stop, x.MinimumBoundary, x.MinimumGround };
        }).ToArray();

        var (root, _) = Seed240(lab, "standing");
        var g = Carrier234(lab);
        var plant = Plant238(lab, g, root.Variant);
        var stages = ReadPlain214<JsonElement>(Prior240(lab, "bands/speed-bands.json")).GetProperty("Stages");
        var physical = PhysicalBend239(root.Source);
        var band = stages.EnumerateArray().SelectMany(stage => stage.GetProperty("Rows").EnumerateArray().Select(row =>
        {
            int kph = stage.GetProperty("Kph").GetInt32();
            var tune = row.GetProperty("Tune").Deserialize<Tune239>(Json)!;
            double until = root.Initial.Time + 40;
            var run = RunReduced236(lab, plant, root.Initial, root.Station, root.Prefix, .01, until, physical.Finish, root.Anchor,
                (s, station, road, f) => Command239(plant, tune, s, station, road, f, root.Prefix));
            if (run.Digest != row.GetProperty("Digest").GetString()) throw new InvalidDataException("Archived speed-band history drift.");
            var score = Summarize236(run.Motion, run.Initial.Time, root.Station, run.Initial.XY, run.MinimumBoundary,
                run.MinimumGround, run.Stop, physical, 5).Score;
            return new { Kph = kph, tune, run.Digest, run.Stop, score, Commands = kph == 70 ? run.Commands : null };
        })).ToArray();

        var exact = new List<object>();
        foreach (var id in new[] { "established-powered-slide", "standing-full-launch" })
        {
            var input = Case238(lab, id);
            var control = Replay238(lab, g, input);
            var frozen = Read199<JsonElement>(Prior240(lab, $"handling/handling-{id}.json.gz"));
            var digest = Digest46(lab, g, input.Tape.Clock, control);
            var expected = frozen.GetProperty("Exact").Deserialize<RunDigest46>(Json)!;
            if (!SameMotion46(digest, expected) || digest.Boundary != expected.Boundary || digest.Ground != expected.Ground)
                throw new InvalidDataException("Exact C reference drift.");
            foreach (var mesh in Meshes238)
            {
                var old = frozen.GetProperty("Variants").EnumerateArray().Single(r => r.GetProperty("Id").GetString() ==
                    root.Variant.Id && r.GetProperty("Mesh").GetDouble() == mesh);
                var model = Plant238(lab, g, root.Variant with { GroundSweep239 = false });
                var initial = model.Map(g, input.Tape.Seed.State, input.Last);
                var r = RunReduced236(lab, model, initial, input.Tape.Seed.Distance, input.Tape.Tape, mesh, initial.Time + input.Seconds, null);
                if (r.Digest != old.GetProperty("Digest").GetString() || r.Stop != old.GetProperty("Stop").GetString())
                    throw new InvalidDataException("Reduced slide/launch reference drift.");
                exact.Add(new { Id = id, Mesh = mesh, R = r.Digest, C = digest, r.Stop });
            }
        }
        var trimOutput = Path.Combine(output, "trims");
        Directory.CreateDirectory(trimOutput);
        Equilibria239(lab, trimOutput, "coupled-three-axis");
        var regenerated = Read199<Trim239[]>(Path.Combine(trimOutput, "trim-coupled-three-axis.json.gz"));
        var oldTrim = Read199<Trim239[]>(Prior240(lab, "equilibria/trim-coupled-three-axis.json.gz"));
        if (regenerated.Count(r => r.Sustainable) != 31 || !regenerated.Zip(oldTrim).All(pair =>
             pair.First.State == pair.Second.State && pair.First.Residual == pair.Second.Residual &&
             pair.First.Sustainable == pair.Second.Sustainable && pair.First.Feedback.Digest == pair.Second.Feedback.Digest))
            throw new InvalidDataException("Archived equilibria changed.");
        Save(Path.Combine(output, "baseline.json"), new { Replays = baseline, Bands = band, Matched = exact, SuccessfulEquilibria = 31 });
    }

    private static void Intervene240(Lab38 lab, string output)
    {
        var atlas = Atlas240(lab);
        var (root, baseTune) = Seed240(lab, "standing");
        var stages = ReadPlain214<JsonElement>(Prior240(lab, "bands/speed-bands.json")).GetProperty("Stages");
        var treatments = new (string Id, LateralMode240 Mode, double Cap, bool Atlas, double Preview)[]
        {
            ("fixed-6.5", LateralMode240.Fixed, 6.5, false, 0), ("fixed-8", LateralMode240.Fixed, 8, false, 0),
            ("fixed-10", LateralMode240.Fixed, 10, false, 0), ("fixed-12", LateralMode240.Fixed, 12, false, 0),
            ("fixed-14", LateralMode240.Fixed, 14, false, 0), ("contact", LateralMode240.Contact, 14, false, 0),
            ("viable", LateralMode240.Viability, 14, false, 0), ("viable-atlas", LateralMode240.Viability, 14, true, 0),
            ("viable-forecast", LateralMode240.Viability, 14, false, .24), ("viable-both", LateralMode240.Viability, 14, true, .24)
        };
        var tuples = stages.EnumerateArray().Single(x => x.GetProperty("Kph").GetInt32() == 70).GetProperty("Rows").EnumerateArray()
            .Select(r => r.GetProperty("Tune").Deserialize<Tune239>(Json)!).Concat([baseTune with { Id = "nominal-65", CornerKph = 65, StraightKph = 73 }])
            .SelectMany(tune => treatments.Select(x => new Policy240(tune with { Id = tune.Id + "-" + x.Id }, x.Mode, x.Cap, x.Atlas,
                x.Preview, 0, 0, 0, 9))).ToArray();
        var rows = tuples.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(p => Run240(lab, root, p, atlas,
            1, .01, true)).ToArray();
        foreach (var r in rows) Archive240(lab, output, r, true);
        Save(Path.Combine(output, "interventions.json"), rows.Select(r => r.Row).ToArray());
        Console.WriteLine($"Causal interventions: {rows.Count(x => x.Row.Qualified)}/{rows.Length} band completions");
    }

    private static Race240 Run240(Lab38 lab, Root240 root, Policy240 p, AtlasCell240[] atlas, int bends,
        double mesh, bool log, bool measured = false, double? qualifyKph = null, Technique241? technique = null, Timing241? timing = null)
    {
        var g = Carrier234(lab, root.MassShift);
        var model = Plant238(lab, g, root.Variant);
        model.Timing = timing;
        var first = PhysicalBend239(root.Source);
        var windows = Enumerable.Range(0, bends).Select(i =>
        {
            var w = Shift231(first, i);
            return w with { Start = i == 0 ? first.Start : Shift231(first, i - 1).Finish };
        }).ToArray();
        double destination = bends == 8 ? Math.Max(root.Station + 4 * Frame.LapMeters, windows[^1].Finish) : windows[^1].Finish;
        double until = root.Initial.Time + (bends == 8 ? 150 : 16 + 17 * bends);
        List<Decision240>? decisions = log ? [] : null;
        GroundFailure239? failure = null;
        using var process = measured ? Process.GetCurrentProcess() : null;
        var entered = process?.TotalProcessorTime.TotalSeconds ?? 0;
        var run = RunReduced236(lab, model, root.Initial, root.Station, root.Prefix, mesh, until, destination, root.Anchor,
            rejected: r => failure = Failure239(model, r), posture239: true,
            live240: (s, station, road, f, tape) => Drive240(model, g.Base.Mass, p, atlas, s, station, road, f, tape, decisions, technique));
        double processCpu = process is null ? 0 : process.TotalProcessorTime.TotalSeconds - entered;
        var s1 = Summarize236(run.Motion, run.Initial.Time, root.Station, run.Initial.XY, run.MinimumBoundary,
            run.MinimumGround, run.Stop, first, 5).Score;
        double minimum = (qualifyKph ?? p.Tune.CornerKph) - 4;
        bool qualifies = s1.Time.HasValue && s1.MinimumBendKph >= minimum && s1.Plus22Kph > s1.ExitKph + 1;
        var bend = run.Motion.Where(x => x.Station >= first.Entry && x.Station <= first.NextExit).ToArray();
        var ay = bend.Select(x => x.Curvature * Math.Pow(x.Kph / 3.6, 2)).Order().ToArray();
        double Percentile(double q) => ay.Length == 0 ? 0 : ay[(int)Math.Ceiling(q * ay.Length) - 1];
        var lap = Enumerable.Range(1, 4).Select(n => TimeAt240(run, root.Station + n * Frame.LapMeters)).ToArray();
        var result = new Result240(p.Tune.Id, p, s1, qualifies, run.Station, run.End.Time - run.Initial.Time,
            run.Stop, lap[3], Percentile(.5), Percentile(.95), s1.PeakKph ?? 0, run.Cost.Reviews,
            Slides240(bend), run.Digest, Hash46(run.Commands.Skip(root.Prefix.Length)));
        return new(result, run, decisions?.ToArray() ?? [], failure, root, mesh, until, destination, windows, lap, processCpu);
    }

    private static double? TimeAt240(ReducedRun236 run, double station)
    {
        int i = Array.FindIndex(run.Motion, x => x.Station >= station);
        if (i <= 0) return null;
        var a = run.Motion[i - 1];
        var b = run.Motion[i];
        return a.Time - run.Initial.Time + (b.Time - a.Time) * (station - a.Station) / (b.Station - a.Station);
    }

    private static Slide240 Slides240(IEnumerable<Motion236> motion)
    {
        double seconds = 0, longest = 0, accumulated = 0, high = 0, full = 0;
        foreach (var s in motion)
        {
            bool qualifies = s.Drive >= .30 && s.Curvature * Math.Pow(s.Kph / 3.6, 2) >= 1.5 &&
                Math.Abs(Difference38(s.Direction, s.Heading)) >= .07 && Math.Abs(s.RearSlipAngle) >= .09 && s.RearSlip >= .05;
            seconds = qualifies ? seconds + s.Step : 0;
            longest = Math.Max(longest, seconds);
            if (!qualifies) continue;
            accumulated += s.Step;
            if (s.Drive >= .75) high += s.Step;
            if (s.Drive >= .999) full += s.Step;
        }
        return new(longest, accumulated, high, full);
    }

    private static void Archive240(Lab38 lab, string output, Race240 r, bool trace)
    {
        var run = r.Run;
        var model = Plant238(lab, Carrier234(lab, r.Root.MassShift), r.Root.Variant);
        CheckReduced238(lab, model, run, r.Root.Station, r.Mesh, r.Until, r.Destination, r.Root.Anchor);
        var receipt = new Receipt239(r.Root.Variant, r.Root.Id, r.Root.Source, r.Root.Initial, r.Root.Station,
            r.Root.Anchor, r.Mesh, r.Until, r.Destination, run.Commands, run.Digest, run.Stop, run.Station,
            run.MinimumBoundary, run.MinimumGround);
        var bends = r.Windows.Select(w => new
        {
            Window = w,
            Summary = Summarize236(run.Motion, run.Initial.Time, r.Root.Station, r.Root.Initial.XY,
                run.MinimumBoundary, run.MinimumGround, run.Stop, w, 5).Score,
            RecoverySeconds = TimeAt240(run, w.Finish)
        }).ToArray();
        Save(Path.Combine(output, r.Row.Id + ".json.gz"), new { r.Row, Receipt = receipt, r.Root, Bends = bends, r.LapSeconds,
            run.Cost, r.ProcessCpu, run.Energy, End = run.End, r.Failure, r.Decisions, CommandOnly = true,
            Motion = trace ? run.Motion : null }, true);
    }

    private static void Replay240(Lab38 lab, string archive)
    {
        var o = Read199<JsonElement>(archive);
        var r = o.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
        var root = o.GetProperty("Root").Deserialize<Root240>(Json)!;
        var model = Plant238(lab, Carrier234(lab, root.MassShift), r.Variant);
        var run = RunReduced236(lab, model, r.Initial, r.Station, r.Commands, r.Mesh, r.Until, r.Finish, r.Anchor);
        if (run.Digest != r.Digest || run.MinimumBoundary != r.Boundary || run.MinimumGround != r.Ground || run.Stop != r.Stop ||
            run.Station != r.EndStation || run.End != o.GetProperty("End").Deserialize<StateR>(Json))
            throw new InvalidDataException($"Study 240 standalone replay disagrees: {archive}");
        Console.WriteLine($"{Path.GetFileName(archive)}: {run.Digest}");
    }
}
