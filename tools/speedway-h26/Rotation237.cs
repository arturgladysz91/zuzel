using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Rotation237(Lab38 lab, string output, string mechanical)
    {
        var g = Carrier234(lab);
        var seat = NominalSupport216.SeatedReference(g, Gravity216);
        var p = new ReducedPlant236.Parameters(Grip236(g.Base.Mass), lab.Fixture.Ratio,
            SteeringRate: Steering217.SteeringRateRadiansPerSecond);
        var definitions = new ReducedPlant236.Variant237[]
        {
            new("R2", Coupled: true), new("R2-no-rear-gyro", Coupled: true, RearGyro: false),
            new("R2-no-crank-gyro", Coupled: true, CrankGyro: false),
            new("R2-diagonal", Coupled: true, CrossInertia: false),
            new("R2-boot", Coupled: true, Boot: true)
        };
        var results = new List<object>();
        var bootMeshes = new List<object>();
        foreach (var id in new[] { "positive-steer-pair", "negative-countersteer", "120-kph-preparation",
            "established-powered-slide", "held-reverse-steer", "held-curve", "held-boot-load" })
        {
            var source = RootJson();
            var tape = source.GetProperty("Tape").Deserialize<Tape48>(Json)!;
            var forces = source.GetProperty("Last").Deserialize<Forces215>(Json);
            var baseline = source.GetProperty("C").GetProperty("Profile").Deserialize<Motion236[]>(Json)!;
            double seconds = source.GetProperty("Seconds").GetDouble(), begin = tape.Seed.State.Time;
            var group = definitions.Select(v =>
            {
                var model = new ReducedPlant236(g, seat, lab.Fixture.Release, p, v);
                var state = model.Map(g, tape.Seed.State, forces);
                var run = RunReduced236(lab, model, state, tape.Seed.Distance, tape.Tape, .010, begin + seconds, null);
                var replay = RunReduced236(lab, model, state, tape.Seed.Distance, run.Commands, .010, begin + seconds, null);
                if (run.Digest != replay.Digest || run.End != replay.End)
                    throw new InvalidDataException("Ablated R replay mismatch.");
                var compare = Responses(baseline, run.Motion, begin);
                var f = model.Advance(state, tape.Tape, .0001).Forces;
                var row = new { Variant = v.Id, run.Stop, Duration = run.End.Time - begin,
                    Complete = run.End.Time >= begin + seconds - 1e-8, Errors = Errors(compare),
                    RBootImpulse = run.Motion.Sum(x => x.BootNormal * x.Step), RPeakBoot = run.Motion.Select(x => x.BootNormal).DefaultIfEmpty().Max(),
                    First = f.Rotation, run.Energy, run.Cost, CommandOnly = true, Exact = true, Replayed = replay.Digest, run.Digest };
                return new { Row = row, run.Initial, run.End, Queue = run.Commands, Samples = run.Motion };
            }).ToArray();
            Save(Path.Combine(output, id + ".json.gz"), new { Id = id, Seed = tape.Seed, Compare = group }, true);
            results.Add(new { Id = id, Rows = group.Select(x => x.Row) });
            if (id is "established-powered-slide" or "positive-steer-pair" or "held-boot-load")
            {
                var boots = new ReducedPlant236(g, seat, lab.Fixture.Release, p, definitions[^1]);
                var start = boots.Map(g, tape.Seed.State, forces);
                var rows = new[] { .005, .010, .020 }.Select(mesh =>
                {
                    var rr = RunReduced236(lab, boots, start, tape.Seed.Distance, tape.Tape, mesh, begin + seconds, null);
                    var check = RunReduced236(lab, boots, start, tape.Seed.Distance, rr.Commands, mesh, begin + seconds, null);
                    if (rr.Digest != check.Digest) throw new InvalidDataException("Boot mesh replay drift.");
                    return new { Mesh = mesh, Time = rr.End.Time - begin, rr.Stop, rr.MinimumGround, rr.MinimumBoundary,
                        rr.Digest, Replayed = check.Digest, CommandOnly = true, Errors = Errors(Responses(baseline, rr.Motion, begin)),
                        SpeedKph = rr.End.Velocity.Norm * 3.6, BootImpulse = rr.Motion.Sum(x => x.BootNormal * x.Step) };
                }).ToArray();
                bootMeshes.Add(new { Id = id, Rows = rows });
            }

            JsonElement RootJson() => Read199<JsonElement>(Path.Combine(mechanical, id + ".json.gz"));
        }
        Save(Path.Combine(output, "isolated-coupling.json"), new { Configurations = definitions, Cases = results });
        Save(Path.Combine(output, "coupled-boot-mesh.json"), bootMeshes);
    }

    private static void RotationCost237(Lab38 lab, string output, string mechanical)
    {
        var g = Carrier234(lab);
        var seat = NominalSupport216.SeatedReference(g, Gravity216);
        var p = new ReducedPlant236.Parameters(Grip236(g.Base.Mass), lab.Fixture.Ratio,
            SteeringRate: Steering217.SteeringRateRadiansPerSecond);
        var models = new (string Name, ReducedPlant236.Variant237? Variant)[]
        {
            ("R0", null), ("R2", new("R2", Coupled: true)), ("R2-boot", new("R2-boot", Coupled: true, Boot: true))
        };
        var cases = new[] { "standing-full-launch", "established-powered-slide", "positive-steer-pair" }.Select(id =>
        {
            var value = Read199<JsonElement>(Path.Combine(mechanical, id + ".json.gz"));
            return new Mechanical237(id, value.GetProperty("Tape").Deserialize<Tape48>(Json)!,
                value.GetProperty("Last").Deserialize<Forces215>(Json), value.GetProperty("Seconds").GetDouble(),
                value.GetProperty("Standing").GetBoolean(), "timing", []);
        }).ToArray();
        Benchmark237(lab, g, seat, p, models, cases, Original229(lab, "recovery", "recovery-21").Trial.Window, output);
    }
}
