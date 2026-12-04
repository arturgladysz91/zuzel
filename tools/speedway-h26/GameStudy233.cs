using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private const string Base233 = "826b6db501a33f8b239ca81a9a9ab9b37fe33bd5";
    private static readonly GameOptions233 Exact233 = new(ExactGeometry: true);
    private static readonly GameOptions233 Bounded233 = Exact233 with { BoundedController = true };
    private static GamePhysics232 RaceModel233(string model) =>
        GamePhysics232.Find(model) with { Name = model + "-race", DeferredAuthority = true };

    private static Geometry215 Plant233(Lab38 lab, GamePhysics232 model, GameOptions233? options = null,
        double massDelta = 0)
    {
        var basis = lab.Fixture.Base;
        if (massDelta != 0)
            basis = Geometry214.Fixture(basis.Mass + massDelta, basis.RiderMass + massDelta,
                Physics.TwoContactBike ?? TwoContactBikeParameters.Default,
                Physics.RearWheel ?? RearWheelParameters.Default, basis.YawCentral);
        return new(basis with { CrankInertia = model.CrankInertia, WheelInertia = model.RearInertia },
            Axes215.All, new Leg216(), H36Footprint, gamePhysics: model, gameOptions: options);
    }

    private static Plan45 Basis233(Lab38 lab) => Guides46(lab).Single(p => p.Name == "H44-A225").Route;
    private static Envelope48 Envelope233(Lab38 lab)
    {
        var path = Path.Combine(lab.Root, "data", "experiments", "speedway232");
        return Calibration232(path, "B");
    }

    private static void GameStudy233(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "baseline": Baseline233(lab, output); break;
            case "sustain": Sustain233(lab, output); break;
            case "mesh": Mesh233(lab, output); break;
            case "runtime": Runtime233(lab, output); break;
            case "fast-primary": Runtime233(lab, output, primaryProbeSeconds: .022); break;
            case "race": Race233(lab, output); break;
            case "recourse": Recourse233(lab, output); break;
            case "robust": Robust233(lab, output); break;
            case "multi": Multi233(lab, output); break;
            case "forecast": Forecast233(lab, output, arguments[1]); break;
            case "forecast-stress":
                foreach (string recording in arguments.Skip(1)) Forecast233(lab, output, recording, stress: true);
                break;
            case "mesh-lap": MeshLap233(lab, output); break;
            case "native-control": NativeControl233(output); break;
            default: throw new ArgumentException("Expected baseline, sustain, mesh, runtime, fast-primary, race, recourse, robust, multi, forecast, forecast-stress, mesh-lap or native-control.");
        }
    }

    private static void Baseline233(Lab38 lab, string output)
    {
        string parent = Path.Combine(lab.Root, "data", "experiments", "speedway232");
        var names = new[] { "A", "B", "E" };
        var recordings = names.SelectMany(model =>
        {
            string dir = model == "A" ? parent : Path.Combine(parent, "held-comparisons", model);
            return new[] { "A", "B", "C", "D" }.Select(seed => (
                Geometry: Plant233(lab, RaceModel233(model)), Variant: model,
                Path: Path.Combine(dir, "game-held-" + seed + ".json.gz"), Key: "Tape"));
        }).Concat(new[] {
            (Geometry: Plant233(lab, RaceModel233("B") with { DeferredAuthority = false, Name = "B" }), Variant: "B",
             Path: Source46(lab,232,"speed/B/B-100-0-commands.json.gz"), Key: "Tape"),
            (Geometry: lab.Geometry(true), Variant: "Stock",
             Path: Source46(lab,229,"limit/limit-17-875.json.gz"), Key: "Tape")
        });
        var holds = recordings.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var tape = Read199<JsonElement>(job.Path).GetProperty(job.Key).Deserialize<Tape48>(Json)!;
            var run = Replay48(lab, job.Geometry, tape);
            Console.WriteLine($"{job.Variant}:{tape.Name} exact");
            return new { job.Variant, tape.Name, CommandOnly = true, tape.Expected, Actual = Digest46(lab, job.Geometry, tape.Clock, run) };
        }).ToArray();
        Save(Path.Combine(output, "baseline.json"), new { Base233, Runs = holds });

        var anchors = new[] { "straight-100", "straight-110", "straight-120", "slide", "exit" };
        var pulses = (from v in new[] { "A", "B", "E" } from s in anchors from input in new[] { "closed", "part", "high", "full" }
                      select (v, s, input)).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            string id = $"{job.v}-{job.s}-{job.input}";
            var raw = Read199<JsonElement>(Path.Combine(parent, "pulses", id + ".json.gz"));
            var model = raw.GetProperty("Model").Deserialize<GamePhysics232>(Json)!;
            var tape = raw.GetProperty("Archive").Deserialize<Tape48>(Json)!;
            var g = Plant232(lab, model);
            var replay = Replay48(lab, g, tape);
            return new { Id = id, CommandOnly = true, tape.Expected, Actual = Digest46(lab, g, tape.Clock, replay) };
        }).ToArray();
        Save(Path.Combine(output, "pulse-parity.json"), pulses);
    }

    private static Start47 Seed233(Lab38 lab, Geometry215 g, double deltaKph = 0, double offset = 0)
    {
        var reference = Autonomous48(lab);
        var equilibrium = SteadyCircle215(lab.Engine(g), g, lab.Fixture.Rest(g, NominalSupport216),
            (40 + deltaKph) / 3.6, 0, reference.Seed.State.Time, lab.Fixture.Ratio, balanceRider: true);
        if (equilibrium.Residual > .005) throw new InvalidOperationException("Rolling equilibrium residual exceeded .005.");
        double station = reference.Seed.Distance;
        return new(new(Place36(equilibrium.State, lab.Bend.Entry + station, 8.2 + offset), station),
            [], reference.Clock, null, reference.Clock.Review!.Anchor!.Value);
    }

    private static void Runtime233(Lab38 lab, string output, double? primaryProbeSeconds = null)
    {
        var nominal = Autonomous48(lab);
        var basis = Basis233(lab);
        double referenceFeedbackSeconds = basis.FeedbackSeconds;
        bool shortPrimary = primaryProbeSeconds.HasValue;
        if (primaryProbeSeconds is { } probe)
        {
            if (probe >= referenceFeedbackSeconds) throw new ArgumentOutOfRangeException(nameof(primaryProbeSeconds));
            // Shorten the steering inversion while preserving physical activation, accepted steps and rescue.
            basis = basis with { FeedbackSeconds = probe };
        }
        var root = new Start47(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
        var stock = lab.Geometry(true);
        (string Name, GamePhysics232 Model, GameOptions233? Options)[] recipes = shortPrimary
            ? [("C-short-1", RaceModel233("B"), Bounded233), ("C-short-2", RaceModel233("B"), Bounded233)]
            : [("A", RaceModel233("A"), null), ("B-reference", GamePhysics232.Find("B"), null),
                ("B", RaceModel233("B"), null), ("C", RaceModel233("B"), Exact233),
                ("C-bounded", RaceModel233("B"), Bounded233)];
        var results = recipes.Select(recipe =>
        {
            var (name, model, options) = recipe;
            var g = Plant233(lab, model, options);
            var start = Match232(root, stock, g);
            _ = RunLine47(lab, g, basis, start with
            { Clock = End229(start.Clock, start.Seed.State.Time + .35) }, nominal.Proposal, Four45);
            long wall = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
            var live = RunLine47(lab, g, basis, start, nominal.Proposal, Four45);
            double elapsed = Stopwatch.GetElapsedTime(wall).TotalSeconds;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var proof = Capture229(lab, g, name, start.Clock, live);
            var counts = new GameCost232();
            CanonicalRun46 replay;
            try { GameCost232.Current = counts; replay = Replay48(lab, g, proof); }
            finally { GameCost232.Current = null; }
            var digest = Digest46(lab, g, start.Clock, replay);
            var f = live.Motion.Flight;
            var misses = live.Decisions.Where(r => r.Milliseconds > 50).Select(r =>
            {
                int i = Array.FindLastIndex(f.Steps, v => v.After.Time <= r.Time + 1e-10);
                var at = i < 0 ? start.Seed.State : f.Steps[i].After;
                var queue = live.Motion.Tape.Where(q => q.Requested < r.Time - 1e-10 && q.Time >= at.Time - 1e-9);
                return new { Review = r, State = at, Pending = queue, Last = i < 0 ? null : f.Steps[i].Forces };
            }).ToArray();
            Save(Path.Combine(output, name + "-runtime.json.gz"), new { Tape = proof, Live = live.Decisions, Misses = misses,
                CommandOnly = true, Replayed = digest, Profile = ProfileLine47(lab, g, replay, 14) }, true);
            Console.WriteLine($"{name}: wall {elapsed:F2} s, {misses.Length} misses, {f.Stop}");
            return new { Name = name, Model = model, Options = options, Wall = elapsed, AllocatedBytes = allocated,
                live.ControllerCpu, live.IntegrationCpu, Timing = Timing44(live.Decisions), SimulatedSeconds = f.Final.State.Time - start.Seed.State.Time,
                ForecastSteps = live.Decisions.Sum(x => x.ForecastSteps), Complete = f.Final.Distance >= Four45, Digest = digest, Costs = counts.Receipt() };
        }).ToArray();
        var runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
        if (shortPrimary)
            Save(Path.Combine(output, "runtime.json"), new { Base233, Workers = 1, ReactionSeconds216,
                Runtime = runtime, basis.FeedbackSeconds, ReferenceFeedbackSeconds = referenceFeedbackSeconds, Results = results,
                RepeatExact = SameMotion46(results[0].Digest, results[1].Digest) });
        else
            Save(Path.Combine(output, "runtime.json"), new { Base233, Workers = 1, ReactionSeconds216,
                Runtime = runtime, Results = results,
                TierExact = SameMotion46(results[1].Digest, results[2].Digest),
                OptimizationExact = SameMotion46(results[2].Digest, results[3].Digest) &&
                    results[2].Digest.Boundary == results[3].Digest.Boundary && results[2].Digest.Ground == results[3].Digest.Ground });
    }
}
