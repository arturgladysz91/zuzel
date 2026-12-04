using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private const string Base234 = "ed18149c831f90b645840b0e8b015ca914114b61";
    private const double ReviewProbe234 = .110;
    private static Geometry215 Carrier234(Lab38 lab, double mass = 0, double soil = 0) =>
        Plant233(lab, RaceModel233("B") with { SoilResistance = soil }, Exact233, mass);

    private static string Source234(Lab38 lab, string suffix) =>
        Path.Combine(lab.Root, "data", "experiments", "speedway233", suffix);

    private static Tape48 Tape234(string source) =>
        Read199<JsonElement>(source).GetProperty("Tape").Deserialize<Tape48>(Json)!;

    private static Start47 Start234(Lab38 lab, Geometry215 g)
    {
        var nominal = Autonomous48(lab);
        return Match232(new(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value), lab.Geometry(true), g);
    }

    private static void Study234(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "baseline": Baseline234(lab, output); break;
            case "train": Train234(lab, output); break;
            case "causes": Causes234(lab, output); break;
            case "benchmark": Benchmark234(lab, output, arguments[1]); break;
            case "hybrid": Benchmark234(lab, output, arguments[1], guarded: true); break;
            case "sport-hybrid": Sport234(lab, output, arguments[1], "H"); break;
            case "sport-anchored": Sport234(lab, output, arguments[1], "H", anchored: true); break;
            case "anchored-online": AnchoredOnline234(lab, output, arguments[1], arguments[2]); break;
            case "sport": Sport234(lab, output, arguments[1]); break;
            case "held": HeldStudy234(lab, output, arguments[1]); break;
            case "multi": Multi234(lab, output, arguments[1]); break;
            case "native": Native234(lab, output, arguments[1]); break;
            default: throw new ArgumentException("Expected baseline, train, causes, benchmark, sport, held, multi or native.");
        }
    }

    private static void Baseline234(Lab38 lab, string output)
    {
        var freeze = ReadPlain214<JsonElement>(Source234(lab, "robust/freeze.json"));
        var held = freeze.GetProperty("Held").Deserialize<Held233[]>(Json)!;
        var cases = held.Select(h => (h.Name, File: Source234(lab, $"robust/{h.Name}.json.gz"), h.RiderMassDelta, h.Soil))
            .Concat(new[] { ("C-nominal", Source234(lab, "runtime/C-runtime.json.gz"), 0d, 0d),
                ("B-100-0", Source46(lab, 232, "speed/B/B-100-0-commands.json.gz"), 0d, 0d) })
            .Concat(FailedApproaches234().Select(id => (id, Source234(lab, $"recourse/tapes/{id}.json.gz"), 0d, 0d)));
        var rows = cases.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var (name, file, mass, soil) = job;
            var tape = Tape234(file);
            var g = Carrier234(lab, mass, soil);
            var run = Replay48(lab, g, tape);
            var digest = Digest46(lab, g, tape.Clock, run);
            var exact = SameMotion46(tape.Expected, digest) && tape.Expected.Ground == digest.Ground &&
                tape.Expected.Boundary == digest.Boundary;
            if (!exact) throw new InvalidDataException($"Baseline {name} differs from its accepted-motion receipt.");
            Console.WriteLine($"{name} bitwise exact");
            return new { Name = name, Exact = exact, CommandOnly = true, Expected = tape.Expected, Actual = digest,
                run.Motion.Flight.Stop };
        }).ToArray();
        Save(Path.Combine(output, "baselines.json"), new { Base234, PriorHoldouts = held.Length, rows,
            Options = Exact233, Physics = RaceModel233("B"), Basis233(lab).FeedbackSeconds, ReactionSeconds216 });
    }

    private static string[] FailedApproaches234() => ["recourse-00", "recourse-03", "recourse-04", "recourse-53"];

    private static Start47 Review234(CanonicalRun46 run, Tape48 tape, double time)
    {
        int i = Array.FindLastIndex(run.Motion.Flight.Steps, step => step.After.Time <= time + 1e-10);
        return i < 0 ? new(tape.Seed, Prefix234(tape, time), tape.Clock, null, tape.Clock.Review!.Anchor!.Value)
            : AtReview48(run, tape.Clock, i);
    }

    private static Activation215[] Prefix234(Tape48 tape, double review) =>
        tape.Tape.TakeWhile(c => c.Requested < review - ReviewTolerance46).ToArray();

    private readonly record struct Certificate234(string Stop, int Steps, double Boundary, double Ground,
        State215 End, Forces215? Last, double DirectionChange, double EnergyChange)
    {
        internal bool Verified => Stop == "verified interval";
    }

    private static Certificate234 Verify234(Lab38 lab, Geometry215 g, UnifiedModel215 model,
        Checkpoint38 at, Activation215[] history, Command215 action, double horizon = ReviewProbe234,
        double delay = ReactionSeconds216, bool fullHistory = false)
    {
        var (state, queue) = fullHistory
            ? (at.State, Submit38(at, history, action))
            : PendingAction234.Compact(at.State, history, action, delay);
        var seed = at with { State = state };
        var f = Window38(lab, g, model, seed, queue, horizon, H36Footprint, exact: true, forecast: true, maxSteps: 120);
        return CertificateFrom234(g, f, at.State);
    }

    private static Certificate234 CertificateFrom234(Geometry215 g, Flight38 f, State215 original)
    {
        var last = f.Steps.LastOrDefault();
        return new(f.Stop, f.Steps.Length, f.Boundary, f.Ground, f.Final.State, last?.Forces,
            Difference38(Heading38(f.Final.State), Heading38(original)),
            last is null ? 0 : last.EnergyAfter - f.Steps[0].EnergyBefore);
    }
}
