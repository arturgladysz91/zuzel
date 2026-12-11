using System.Globalization;
using System.Text.Json;
using SharedWorldSpeedway;
using StateR = SpeedwayHandling.ReducedPlant236.State;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Campaign240(Lab38 lab, string output, string? stopAt)
    {
        var atlas = Atlas240(lab);
        var (root, starting) = Seed240(lab, "standing");
        int max = stopAt is null ? 90 : int.Parse(stopAt, CultureInfo.InvariantCulture);
        var all = new List<Result240>();
        var finalists = new List<Policy240>();
        Policy240 anchor = new(starting, LateralMode240.Fixed, 8, false, 0, 0, 0, 0, 9);
        foreach (int kph in new[] { 65, 70, 75, 80, 85, 90 }.Where(k => k <= max))
        {
            var plans = Propose240(anchor, starting, kph, kph + 8, $"band-{kph}", 72);
            var results = Search(plans, kph, $"band-{kph}");
            var qualified = results.Where(x => x.Qualified).ToArray();
            if (qualified.Length == 0) break;
            finalists.AddRange(qualified.Take(5).Select(x => x.Policy));
            anchor = qualified[0].Policy;
        }
        var bestBand = finalists.OrderByDescending(x => x.Tune.CornerKph).FirstOrDefault() ?? anchor;
        foreach (int straight in new[] { 80, 90, 100, 105, 110 })
        {
            const int count = 60;
            var plans = Propose240(bestBand, starting, bestBand.Tune.CornerKph, straight, $"straight-{straight}", count, independent: true);
            var results = Search(plans, bestBand.Tune.CornerKph, $"straight-{straight}");
            finalists.AddRange(results.Where(x => x.Qualified).Take(4).Select(x => x.Policy));
            if (!results.Any(x => x.Qualified && x.PeakStraight >= straight - 2)) break;
        }
        // The sliding objective shares the accepted first-bend gate. No angle or
        // yaw moment is imposed. Its weight only changes the selected actuator requests.
        var slidePlans = Propose240(bestBand, starting, bestBand.Tune.CornerKph, Math.Max(78, bestBand.Tune.StraightKph),
            "slide", 60, independent: true).Select((p, i) => p with { Slide = .12 + .85 * Radical47(i + 1, 11),
                Mode = i % 2 == 0 ? LateralMode240.Contact : LateralMode240.Viability,
                PreviewCost = .06 + .36 * Radical47(i + 1, 5), Tune = p.Tune with { Foot = .75 * Radical47(i + 1, 7) } }).ToArray();
        var slides = Search(slidePlans, bestBand.Tune.CornerKph, "slide");
        finalists.AddRange(slides.Where(x => x.Qualified).Take(3).Select(x => x.Policy));
        Save(Path.Combine(output, "finalists.json"), new { Finalists = finalists.Distinct().ToArray(),
            Start = root, BestBand = bestBand, Summary = all.ToArray() });

        Result240[] Search(Policy240[] plans, double band, string group)
        {
            var evaluated = plans.AsParallel().AsOrdered().WithDegreeOfParallelism(6)
                .Select(p => Run240(lab, root, p, atlas, 1, .01, false, qualifyKph: band).Row)
                .DistinctBy(r => r.CommandDigest).ToArray();
            var ordered = evaluated.OrderByDescending(x => x.Qualified)
                .ThenBy(x => x.Qualified ? x.Score.Time : double.PositiveInfinity)
                .ThenByDescending(x => x.EndStation).ToArray();
            all.AddRange(ordered);
            var archive = ordered.Take(4).Concat(evaluated.OrderByDescending(x => x.PeakStraight).Take(1))
                .Concat(group == "slide" ? evaluated.OrderByDescending(x => x.Slide.Longest).Take(4) : []);
            foreach (var row in archive.DistinctBy(x => x.Id))
            {
                var proof = Run240(lab, root, row.Policy, atlas, 1, .01, true, qualifyKph: band);
                if (proof.Row.Digest != row.Digest) throw new InvalidDataException("Candidate full instrumentation perturbed results.");
                Archive240(lab, output, proof, true);
            }
            Save(Path.Combine(output, group + ".json"), new { Requested = plans.Length, Unique = evaluated.Length,
                Kph = band, Group = group, Rows = ordered });
            Console.WriteLine(FormattableString.Invariant($"{group}: {ordered.Count(x => x.Qualified)}/{evaluated.Length} passed; best {ordered[0].Id}, station {ordered[0].EndStation:F1}, peak {ordered.Max(x => x.PeakStraight):F1}"));
            return ordered;
        }
    }

    private static Policy240[] Propose240(Policy240 best, Tune239 fallback, double corner, double straight, string prefix,
        int size, bool independent = false)
    {
        return Enumerable.Range(0, size).Select(i =>
        {
            double U(int radix) => Radical47(i + 1, radix);
            var source = i < 36 ? best.Tune : fallback;
            var id = FormattableString.Invariant($"{prefix}-{i:00}");
            if (i == 0)
                return best with { Tune = source with { Id = id, CornerKph = corner, StraightKph = straight } };
            double Limit() => new[] { 7.7, 8.6, 9.5, 10.4, 11.6, 12.5, 14d, 15d }[i % 8];
            bool simple = i % 4 == 1 || (i < 9 && !independent);
            var tune = source with { Id = id, CornerKph = corner, StraightKph = straight,
                Line = Math.Clamp(source.Line + .30 * (U(2) - .5), .32, .78),
                LeadMeters = Math.Clamp(source.LeadMeters + 22 * (U(3) - .5), 8, 41),
                RollGain = Math.Clamp(source.RollGain + 55 * (U(5) - .46), 15, 69),
                Damping = Math.Clamp(source.Damping + 12 * (U(7) - .39), 5, 19),
                SteeringHorizon = Math.Clamp(source.SteeringHorizon + .12 * (U(11) - .5), .065, .18),
                LeanScale = Math.Clamp(source.LeanScale + .50 * (U(13) - .63), .81, 1.24),
                Posture = .02 + .125 * U(17), Foot = i % 3 == 2 ? .80 * U(19) : 0 };
            return simple ? new(tune, LateralMode240.Fixed, Limit(), false, 0, 0, 0, 0, 9) :
                new(tune, (LateralMode240)(i % 3), Limit(), i % 2 == 0, .04 + .45 * U(23),
                    i % 6 == 0 ? 0 : .20 * U(29), independent ? 1.45 + 2.45 * U(31) : i % 4 == 2 ? 2.7 : 0,
                    0, i % 4 == 3 ? 9 : 7);
        }).ToArray();
    }

    private static void Races240(Lab38 lab, string output, string shortlist, string? policyPath)
    {
        var atlas = Atlas240(lab);
        var (standing, tune) = Seed240(lab, "standing");
        var (rolling, _) = Seed240(lab, "rolling-C");
        var baseline = new Policy240(tune with { Id = "baseline-239" }, LateralMode240.Fixed, 6.5,
            false, 0, 0, 0, 0, 9);
        var fleet = ReadPlain214<JsonElement>(Path.Combine(shortlist, "finalists.json"))
            .GetProperty("Finalists").Deserialize<Policy240[]>(Json)!;
        if (policyPath is not null) fleet = [ReadPlain214<Policy240>(policyPath)];
        var stages = fleet.AsParallel().AsOrdered().WithDegreeOfParallelism(5)
            .Select(p => Run240(lab, standing, p, atlas, 2, .01, false)).ToArray();
        var linked = stages.Where(r => r.Run.Station >= r.Destination).OrderBy(x => x.Row.AcceptedSeconds).ToArray();
        var ordered = linked.Take(8).Concat(linked.OrderByDescending(x => x.Run.MinimumBoundary *
            Math.Sqrt(x.Run.MinimumGround)).Take(2)).DistinctBy(x => x.Row.Id).ToArray();
        var result = ordered.AsParallel().AsOrdered().WithDegreeOfParallelism(5)
            .Select(r => Run240(lab, standing, r.Row.Policy, atlas, 8, .01, false)).ToArray();
        var successful = result.Where(r => r.Run.Station >= r.Destination).OrderBy(r => r.Row.Circuit4).ToArray();
        var quickest = successful.FirstOrDefault()?.Row.Policy ?? baseline;
        var guarded = new[] { .58, .62, .68, .74 }.Select((cap, i) => quickest with {
            LaunchCeiling = cap, Tune = quickest.Tune with { Id = quickest.Tune.Id + $"-launch-{i}" }
        }).ToArray();
        var coherent = successful.Take(4).Select(x => x.Row.Policy).Concat(guarded).Distinct().AsParallel().AsOrdered()
            .WithDegreeOfParallelism(5).Select(policy => new { Policy = policy,
                Fine = Run240(lab, standing, policy, atlas, 8, .005, false),
                Normal = Run240(lab, standing, policy, atlas, 8, .010, false),
                Coarse = Run240(lab, standing, policy, atlas, 8, .020, false) }).ToArray();
        var portable = coherent.Where(x => x.Fine.Run.Station >= x.Fine.Destination && x.Normal.Run.Station >= x.Normal.Destination &&
            x.Coarse.Run.Station >= x.Coarse.Destination).OrderBy(x => x.Normal.Row.Circuit4).FirstOrDefault();
        var selected = portable?.Policy ?? quickest;
        Save(Path.Combine(output, "winner.json"), selected);
        foreach (var pair in ordered.Take(3))
        {
            var tagged = pair.Row.Policy with { Tune = pair.Row.Policy.Tune with { Id = "linked-" + pair.Row.Id } };
            var detailed = Run240(lab, standing, tagged, atlas, 2, .01, true);
            Archive240(lab, output, detailed, true);
        }
        foreach (var row in result)
        {
            var tagged = row.Row.Policy with { Tune = row.Row.Policy.Tune with { Id = "screen-" + row.Row.Id } };
            var detailed = Run240(lab, standing, tagged, atlas, 8, .01, true);
            Archive240(lab, output, detailed, false);
        }

        // Measurements are serial and warm, with no logging, concurrent trials or
        // command-only replay inside their recorded process/thread CPU windows.
        var supports = new List<object>();
        foreach (var mesh in Meshes238)
        {
            foreach (var choice in new[] { (Root: standing, Policy: selected, Name: "winner"), (Root: standing, Policy: baseline, Name: "base") })
            {
                var frozen = choice.Policy with { Tune = choice.Policy.Tune with { Id = FormattableString.Invariant(
                    $"{choice.Name}-{mesh:F3}") } };
                _ = Run240(lab, choice.Root, frozen, atlas, 1, mesh, false);
                var measured = Run240(lab, choice.Root, frozen, atlas, 8, mesh, false, true);
                Archive240(lab, output, measured, true);
                supports.Add(new { choice.Name, Mesh = mesh, Row = measured.Row, measured.LapSeconds, measured.ProcessCpu, measured.Run.Cost });
                Console.WriteLine(FormattableString.Invariant($"{frozen.Tune.Id}: four={measured.Row.Circuit4:F4}, wall={measured.Run.Cost.Wall:F3}, misses={measured.Run.Cost.Live240?.Misses}, {measured.Run.Stop}"));
            }
        }
        var rollingPolicy = selected with { Tune = selected.Tune with { Id = "rolling-winner" } };
        Archive240(lab, output, Run240(lab, rolling, rollingPolicy, atlas, 8, .01, true), true);

        var r2Archive = Read199<JsonElement>(Prior240(lab, "progress/progress-standing-R2-boot-0.010.json.gz"));
        var r2Receipt = r2Archive.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
        var r2 = standing with { Id = "R2-standing", Variant = r2Receipt.Variant, Initial = r2Receipt.Initial };
        var comparator = Run240(lab, r2, selected with { Tune = selected.Tune with { Id = "R2-selected" } }, atlas, 8, .01, true);
        Archive240(lab, output, comparator, true);

        var parallel = new Race240[4];
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        double cpu = process.TotalProcessorTime.TotalSeconds;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Parallel.For(0, 4, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            parallel[i] = Run240(lab, standing, selected, atlas, 8, .01, false));
        sw.Stop();
        Save(Path.Combine(output, "races.json"), new { Shortlist = fleet.Length, Selected = selected,
            TwoBends = stages.Select(x => x.Row).ToArray(), FourCircuit = result.Select(x => x.Row).ToArray(),
            FastestAt10Ms = successful.FirstOrDefault()?.Row, R2 = comparator.Row,
            LaunchCases = coherent.Select(x => new { x.Policy, Fine = x.Fine.Row, Normal = x.Normal.Row, Coarse = x.Coarse.Row }),
            Benchmarks = supports, IndependentRiders = new { Count = 4, Wall = sw.Elapsed.TotalSeconds,
                Cpu = process.TotalProcessorTime.TotalSeconds - cpu, Runs = parallel.Select(x => new { x.Row, x.Run.Cost }) } });
    }

    private static void Holdout240(Lab38 lab, string output, string winnerFile)
    {
        var frozen = ReadPlain214<Policy240>(winnerFile);
        var atlas = Atlas240(lab);
        var (baseRoot, tune) = Seed240(lab, "standing");
        var control = new Policy240(tune with { Id = "holdout-base" }, LateralMode240.Fixed, 6.5, false, 0, 0, 0, 0, 9);
        var roots = Enumerable.Range(0, 24).Select(Prepare).ToArray();
        Save(Path.Combine(output, "frozen.json"), new { Winner = frozen, Control = control, Roots = roots });
        var rows = roots.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(root =>
        {
            var trial = Run240(lab, root, frozen with { Tune = frozen.Tune with { Id = root.Id + "-frozen" } }, atlas, 8, .01, false);
            var comparator = Run240(lab, root, control with { Tune = control.Tune with { Id = root.Id + "-base" } }, atlas, 8, .01, false);
            Archive240(lab, output, trial, root.Id is "held-00" or "held-11" or "held-23");
            Archive240(lab, output, comparator, false);
            return new { root.Id, root.MassShift, InitialSpeed = root.Initial.Velocity.Norm, Candidate = trial.Row,
                Control = comparator.Row, CandidateLaps = trial.LapSeconds, ControlLaps = comparator.LapSeconds };
        }).ToArray();
        Save(Path.Combine(output, "holdouts.json"), rows);
        Console.WriteLine($"Holdouts: {rows.Count(x => x.Candidate.Circuit4.HasValue)}/{rows.Length} four-circuit crossings");

        Root240 Prepare(int i)
        {
            double U(int radix) => Radical47(i + 71, radix);
            double mass = (U(2) - .5) * 13;
            var g = Carrier234(lab, mass);
            var model = Plant238(lab, g, baseRoot.Variant);
            var source = baseRoot.Source;
            var road = Frame.Project(new((float)source.State.Center.X, (float)source.State.Center.Y));
            double along = (U(3) - .5) * 5, lateral = (U(5) - .5) * 2.3;
            var newRoad = Frame.At(road.ReferenceMeters + along, road.OffsetMeters + lateral);
            var rider = source.State.Rider + new Vec215((U(7) - .5) * .055, (U(11) - .5) * .052, (U(13) - .5) * .027);
            var physical = g.Supported(source.State with { Rider = rider,
                Center = new(newRoad.Position.X, newRoad.Position.Y, source.State.Center.Z) }, Gravity216, UnifiedModel215.Stiffness);
            physical = g.WithRates(physical, new((U(17) - .5) * .049, 0, (U(19) - .5) * .026), default);
            var checkpoint = new Checkpoint38(physical, source.Distance + along);
            var initial = model.Map(g, physical, null);
            if (i >= 12)
            {
                // Independent legal acceleration from the prepared grid state.
                // This entire bounded launch is replayable. Its final state becomes the rolling root.
                double duration = .62 + .64 * U(23);
                var warm = RunReduced236(lab, model, initial, checkpoint.Distance, [], .01, initial.Time + duration, null,
                    initial.Time, (s, station, r, f) => Command239(model, tune, s, station, r, f, []));
                CheckReduced238(lab, model, warm, checkpoint.Distance, .01, initial.Time + duration, null, initial.Time);
                Save(Path.Combine(output, $"preparation-{i:00}.json.gz"), new { Source = checkpoint, Initial = initial,
                    Mesh = .01, Until = initial.Time + duration, warm.Commands, warm.Digest, warm.Motion, warm.End,
                    warm.MinimumBoundary, warm.MinimumGround, warm.Stop, CommandOnly = true }, true);
                if (warm.Stop != "clock horizon")
                    return new($"held-{i:00}", checkpoint, initial, checkpoint.Distance, baseRoot.Anchor, [], baseRoot.Variant, mass);
                var seed = model.Footprint(warm.End);
                checkpoint = new(seed, warm.Station);
                return new($"held-{i:00}", checkpoint, warm.End, warm.Station, baseRoot.Anchor, warm.Commands, baseRoot.Variant, mass);
            }
            return new($"held-{i:00}", checkpoint, initial, checkpoint.Distance, baseRoot.Anchor, [], baseRoot.Variant, mass);
        }
    }
}
