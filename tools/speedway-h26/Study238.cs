using System.Text.Json;
using SharedWorldSpeedway;
using Load238 = SpeedwayHandling.ReducedPlant236.LoadResponse238;
using Foot238 = SpeedwayHandling.ReducedPlant236.BootFriction238;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static readonly ReducedPlant236.Variant237 Boot238 = new("R2-boot", Coupled: true, Boot: true);
    private static readonly ReducedPlant236.Variant237[] Loads238 =
    [
        Boot238,
        Boot238 with { Id = "axles-18-62", Load = Load238.SeparateAxles, FrontLoadSeconds = .018, RearLoadSeconds = .062 },
        Boot238 with { Id = "axles-62-18", Load = Load238.SeparateAxles, FrontLoadSeconds = .062, RearLoadSeconds = .018 },
        Boot238 with { Id = "pitch", Load = Load238.DynamicPitch },
        Boot238 with { Id = "heave-only", Heave = true },
        Boot238 with { Id = "pitch-heave", Load = Load238.DynamicPitchAndHeave }
    ];
    private static readonly double[] Meshes238 = [.005, .010, .020];
    private static readonly double[] Horizons238 = [.50, 1, 1.50, 2];

    private static void Study238(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "references": References238(lab, output); break;
            case "mechanics": Mechanics238(lab, output); break;
            case "sliding" when arguments.Length == 2: Sliding238(lab, output, Variant238(arguments[1])); break;
            case "recourse": Recourse238(lab, output); break;
            case "cost" when arguments.Length == 2: Cost238(lab, output, Variant238(arguments[1])); break;
            default: throw new ArgumentException("Expected references, mechanics, sliding <variant>, recourse or cost <variant>.");
        }
    }

    private static ReducedPlant236.Variant237 Variant238(string id) => Loads238.Single(v => v.Id == id);

    private static ReducedPlant236 Plant238(Lab38 lab, Geometry215 g, ReducedPlant236.Variant237? v, double soil = 0) =>
        new(g, NominalSupport216.SeatedReference(g, Gravity216), lab.Fixture.Release, GameParameters241(Parameters238(lab, g, soil), v?.Game), v);

    private static ReducedPlant236.Parameters Parameters238(Lab38 lab, Geometry215 g, double soil = 0) =>
        new(Grip236(g.Base.Mass), lab.Fixture.Ratio, SoilShare: soil, SteeringRate: Steering217.SteeringRateRadiansPerSecond);

    private static string Archive238(Lab38 lab, string suffix) => Source46(lab, 237, suffix);

    private static Mechanical237 Case238(Lab38 lab, string id)
    {
        var json = Read199<JsonElement>(Archive238(lab, $"mechanics/{id}.json.gz"));
        return new(id, json.GetProperty("Tape").Deserialize<Tape48>(Json)!, json.GetProperty("Last").Deserialize<Forces215>(Json),
            json.GetProperty("Seconds").GetDouble(), json.GetProperty("Standing").GetBoolean(), json.GetProperty("Dataset").GetString()!, []);
    }

    private static Start47 Start238(Mechanical237 input) => new(input.Tape.Seed, Prefix234(input.Tape, input.Tape.Seed.State.Time),
        input.Tape.Clock, input.Last, input.Tape.Clock.Review!.Anchor!.Value);

    private static CanonicalRun46 Replay238(Lab38 lab, Geometry215 g, Mechanical237 input) => input.Standing
        ? Shoot236(lab, g, Start238(input), input.Tape.Clock, input.Id, input.Tape.Tape, allowStandingLaunch: true)
        : Replay48(lab, g, input.Tape);

    private static (string Id, string Suffix)[] ExactSources238 =>
        [("A-0", "exit/refine/A-0.json.gz"), ("Settled-27", "settled/settled-27.json.gz"),
            ("C-30", "exit/C/C-30.json.gz"), ("D-54", "exit/D/D-54.json.gz")];

    private static SourceMotion236 LoadPublished238(Lab38 lab, string name, Geometry215 g)
    {
        var source = ExactSources238.Single(x => x.Id == name);
        return Load236(lab, source.Id, Archive238(lab, source.Suffix), g);
    }

    private static void References238(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var sources = ExactSources238.Select(x => LoadPublished238(lab, x.Id, g)).Concat([
            Nominal236(lab), Load236(lab, "B-root-2-08", Source237(lab, "exact/B-root/B-root-2-08.json.gz"), g),
            Load236(lab, "limit-17-875", Source46(lab, 229, "limit/limit-17-875.json.gz"), lab.Geometry(true))]).ToArray();
        var exact = sources.Select(x => new { x.Id, x.Tape.Expected,
            Actual = Digest46(lab, x.Plant, x.Tape.Clock, x.Replay) }).ToArray();
        if (exact.Any(x => !SameMotion46(x.Expected, x.Actual) || x.Expected.Boundary != x.Actual.Boundary || x.Expected.Ground != x.Actual.Ground))
            throw new InvalidDataException("Frozen exact C motion or clearance changed.");
        var reduced = (from id in new[] { "positive-steer-pair", "negative-countersteer", "established-powered-slide", "held-boot-load" }
                       let item = Case238(lab, id)
                       from variant in new[] { null, Boot238 }
                       let model = Plant238(lab, g, variant)
                       let historical = Read199<JsonElement>(Archive238(lab, variant is null ? $"mechanics/{id}.json.gz" : $"rotation/{id}.json.gz"))
                       from mesh in Meshes238
                       select Reproduce(item, model, variant, historical, mesh)).ToArray();
        Save(Path.Combine(output, "reference-parity.json"), new { Exact = exact, Reduced = reduced });

        object Reproduce(Mechanical237 item, ReducedPlant236 model, ReducedPlant236.Variant237? variant, JsonElement historical, double mesh)
        {
            var seed = model.Map(g, item.Tape.Seed.State, item.Last);
            var run = RunReduced236(lab, model, seed, item.Tape.Seed.Distance, item.Tape.Tape, mesh, seed.Time + item.Seconds, null);
            string? expected = null;
            if (variant is null)
            {
                var r0 = historical.GetProperty("Variants")[0];
                expected = r0.GetProperty("Receipts").EnumerateArray().Single(r => r.GetProperty("Row").GetProperty("Mesh").GetDouble() == mesh)
                    .GetProperty("Replayed").GetString();
            }
            else if (item.Id is "positive-steer-pair" or "established-powered-slide" or "held-boot-load")
            {
                var boot = ReadPlain214<JsonElement>(Archive238(lab, "rotation/coupled-boot-mesh.json")).EnumerateArray()
                    .Single(x => x.GetProperty("Id").GetString() == item.Id);
                expected = boot.GetProperty("Rows").EnumerateArray().Single(r => r.GetProperty("Mesh").GetDouble() == mesh)
                    .GetProperty("Digest").GetString();
            }
            else if (mesh == .010) expected = historical.GetProperty("Compare").EnumerateArray().Last().GetProperty("Row").GetProperty("Digest").GetString();
            CheckReduced238(lab, model, run, item.Tape.Seed.Distance, mesh, seed.Time + item.Seconds, null);
            if (expected is not null && run.Digest != expected) throw new InvalidDataException($"Frozen {item.Id} variant changed.");
            return new { item.Id, Variant = variant?.Id ?? "R0", Mesh = mesh, Expected = expected, run.Digest, run.Stop,
                Seconds = run.End.Time - seed.Time };
        }
    }

    private static void CheckReduced238(Lab38 lab, ReducedPlant236 plant, ReducedRun236 run, double station,
        double mesh, double until, double? finish, double? review = null)
    {
        var replay = RunReduced236(lab, plant, run.Initial, station, run.Commands, mesh, until, finish, review, posture239: run.Motion.Any(x => x.Attitude239 is not null));
        if (replay.Digest != run.Digest || replay.End != run.End || replay.MinimumBoundary != run.MinimumBoundary ||
            replay.MinimumGround != run.MinimumGround || !replay.Motion.SequenceEqual(run.Motion))
            throw new InvalidDataException("Study 238 reduced command-only replay drift.");
    }

    private static void Cost238(Lab38 lab, string output, ReducedPlant236.Variant237 selected)
    {
        var g = Carrier234(lab);
        (string, ReducedPlant236.Variant237?)[] models = [("R0", null), (Boot238.Id, Boot238),
            (selected.Id + "-shared-geometry", selected with { SharedGeometry = true })];
        if (selected.Id != Boot238.Id) models = [.. models, (selected.Id, selected)];
        var cases = new[] { "standing-full-launch", "established-powered-slide", "positive-steer-pair" }.Select(x => Case238(lab, x)).ToArray();
        Benchmark237(lab, g, NominalSupport216.SeatedReference(g, Gravity216), Parameters238(lab, g), models,
            cases, Original229(lab, "recovery", "recovery-21").Trial.Window, output);
    }
}
