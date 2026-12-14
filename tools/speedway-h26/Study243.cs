using System.Text.Json;
using StateR = SpeedwayHandling.ReducedPlant236.State;
using SharedWorldSpeedway;
using CoreSim.PhysicalSpace;
namespace SpeedwayHandling;

internal static partial class Study191
{
    private const int Final243 = 10;
    private static readonly Plan242 Base243 = new(30, 7, 1.3, .075, .04, .7, 0, 1, .12, 1.4, true, GuardBelow: 1.49, ConditionalNine: true);
    private sealed record Plan243(int Id, double Risk, double Forward, double Power = 0, double Roll = 0, double FootScale = 1, double Rescue = 0, double ReleaseLead = 0, bool Traction = false);
    private struct Path243
    {
        public double Ground, MaxAir, MaxRate, MaxGap, MinFront, RearAtMin;
    }
    internal static double AirRisk243(double air, double gap, double pitchRate) =>
        Math.Max(0, air - .035) / .115 + Math.Max(0, gap - .004) / .025 + Math.Max(0, pitchRate) * Math.Min(.5, air * 5);

    internal static bool Stable243(double speedKph, double rate, double roll, double outward, double frontN) =>
        speedKph >= 30 && Math.Abs(rate) < 1 && Math.Abs(roll) < .8 && Math.Abs(outward) < 3 && frontN > 0;
    private static double Risk243(Plan243 plan, Path243 path, StateR end, double ground)
    {
        double support = AirRisk243(path.MaxAir, path.MaxGap, end.Extra!.Value.PitchRate);
        double closing = Math.Max(0, Math.Sign(end.Roll) * end.RollRate);
        double margin = Math.Min(path.Ground, ground - .08 * closing);
        double danger = Math.Max(0, .028 - margin) / .028;
        double rate = Math.Max(0, path.MaxRate - .85);
        return plan.Risk * support * support + plan.Roll * (danger * danger + rate * rate);
    }

    private static void Study243(string checkout, string output, string[] args)
    {
        var lab = MakeLinkLab40(checkout);
        string Prior(string path) => Source46(lab, 242, path);
        string File243(string path) => Source46(lab, 241, path);
        string PathFor(string name) => Path.Combine(output, name);
        var (seed, _) = Seed240(lab, "standing");
        var root = seed with { Variant = Model241(seed.Variant, "M1") };
        var winner = ReadPlain214<Policy240>(Source46(lab, 240, "race/winner.json")) with { Proposals = 7 };
        var old = ReadPlain214<JsonElement>(File243("races.json")).EnumerateArray().ToArray();
        Policy240 Special(string id) => old.Single(x => x.GetProperty("key").GetString() == "M1-" + id)
            .GetProperty("Row").GetProperty("Policy").Deserialize<Policy240>(Json)! with
        { Proposals = 7 };
        var slide = Special("slide");
        var prior241 = ReadPlain214<Root240[]>(File243("sealed.json")).Select(h => h with { Variant = Model241(h.Variant, "M1", h.Variant.Game!.Grip) }).ToArray();
        var prior242 = ReadPlain214<Root240[]>(Prior("sealed.json"));
        Technique241 Technique(Recovery242 recovery) => new(4, -6, false, 1, false) { Recovery = recovery };
        if (args[0] == "freeze")
        {
            var cases = Enumerable.Range(0, 12).Select(i =>
            {
                double U(int radix) => Radical47(i + 877, radix);
                double mass = (U(2) - .5) * 13, grip = 1 - .09 * U(29);
                var g = Carrier234(lab, mass);
                var v = Model241(root.Variant, "M1", grip);
                var plant = Plant238(lab, g, v);
                var source = root.Source;
                var road = Frame.Project(new((float)source.State.Center.X, (float)source.State.Center.Y));
                double along = (U(3) - .5) * 6;
                var grid = Frame.At(road.ReferenceMeters + along, road.OffsetMeters + (U(5) - .5) * 2.8);
                var rider = source.State.Rider + new Vec215((U(7) - .5) * .052, (U(11) - .5) * .040, (U(13) - .5) * .02);
                var s = g.Supported(source.State with { Rider = rider, Center = new(grid.Position.X, grid.Position.Y, source.State.Center.Z) },
                    Gravity216, UnifiedModel215.Stiffness);
                s = g.WithRates(s, new((U(17) - .5) * .042, 0, (U(19) - .5) * .028), default);
                var initial = plant.Map(g, s, null);
                var start = new Root240($"fresh-{i:00}", new(s, source.Distance + along), initial, source.Distance + along, root.Anchor, [], v, mass);
                if (i < 8) return start;
                double until = initial.Time + (i < 10 ? 2.3 + .35 * U(23) : .54 + .10 * U(23));
                // Normal launch under H61-A, then two challenging legacy handovers with the same physical guards.
                var prep = i < 10 ? Technique(new() { Plan = Base243 }) : null;
                var warm = RunReduced236(lab, plant, initial, start.Station, [], .01, until, null, start.Anchor,
                    live240: (x, d, r, f, t) => Drive240(plant, g.Base.Mass, i < 10 ? winner : winner with { Proposals = 9 }, [], x, d, r, f, t, null, prep));
                CheckReduced238(lab, plant, warm, start.Station, .01, until, null, start.Anchor);
                Save(PathFor($"prep-{i}.json.gz"), new { start, until, warm.Commands, warm.Digest, warm.End, warm.Stop, warm.Station, warm.MinimumBoundary, warm.MinimumGround }, true);
                return warm.Stop != "clock horizon" || warm.End.Velocity.Norm < .5 ? null :
                    start with { Source = new(plant.Footprint(warm.End), warm.Station), Initial = warm.End, Station = warm.Station, Prefix = warm.Commands };
            }).ToArray();
            Save(PathFor("sealed.json"), cases);
            Console.WriteLine($"prepared {cases.Count(x => x != null)} / 12");
            return;
        }


        if (args[0] == "diagnose")
        {
            foreach (var key in new[] { "slide", "known-30-01", "known-30-13", "known-30-22", "known-30-23", "blind-02-final", "blind-10-final", "blind-11-final" })
            {
                var o = Read199<JsonElement>(Prior("run-" + key + ".json.gz"));
                var h = o.GetProperty("Root").Deserialize<Root240>(Json)!;
                var r = o.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                var g = Carrier234(lab, h.MassShift);
                var model = Plant238(lab, g, h.Variant);
                var frames = new Queue<object>();
                var run = RunReduced236(lab, model, r.Initial, r.Station, r.Commands, .01, r.Until, r.Finish, r.Anchor, observed240: x =>
                {
                    if (frames.Count >= 200) frames.Dequeue();
                    frames.Enqueue(Sample(x));
                });
                if (run.Digest != r.Digest || run.Stop != r.Stop) throw new InvalidDataException(key);
                Save(PathFor("failure-" + key + ".json.gz"), new
                {
                    key,
                    run.Stop,
                    run.Digest,
                    frames,
                    requested = r.Commands.Where(c => c.Requested >= run.End.Time - 2.1)
                }, true);
            }
            return;
        }
        object Sample(ReducedPlant236.Step x)
        {
            var s = x.After; var f = x.Forces;
            double clutch = f.ClutchTorque;
            double eff = Engine500Parameters.Default.Efficiency;
            return new
            {
                s.Time,
                s.XY,
                kph = s.Velocity.Norm * 3.6,
                s.Roll,
                s.RollRate,
                s.Yaw,
                s.YawRate,
                s.Steer,
                x.Before.Active.Bike.Drive,
                s.Rider,
                s.FrontAirSeconds,
                s.Pitch,
                s.Extra!.Value.PitchRate,
                f.FrontN,
                f.RearN,
                f.Rotation!.FrontGap,
                f.FxRear,
                f.FyRear,
                f.FyFront,
                f.Details238!.FrontCapacity,
                f.Details238.RearCapacity,
                f.RearSlip,
                f.RearSlipAngle,
                f.EngineRpm,
                clutch,
                torque = clutch * lab.Fixture.Ratio * (clutch < 0 ? 1 / eff : eff),
                f.TyreWatts
            };
        }

        Plan243[] options = [
            new(1,1,0),
            new(2,1,.045),
            new(3,1,0,Roll:.25,FootScale:.35,Rescue:.2),
            new(4,1,0,Roll:.1,FootScale:.15,Rescue:.4),
            new(5,1,.025,.9,.20,.25,.6),
            new(6,1,0,0,.25,.35,ReleaseLead:.25),
            new(7,1,0,0,.25,.35,ReleaseLead:.6),
            new(8,1,0,0,.25,.35,ReleaseLead:1.2),
            new(9,1,0,2,.25,.35,ReleaseLead:.25),
            new(Final243,1,0,2,.25,.35,ReleaseLead:.25,Traction:true)
        ];
        Plan243? Option(int id) => id <= 0 ? null : options.Single(x => x.Id == id);
        Recovery242 Control(int id) => new() { Plan = id < 0 ? null : Base243, Dynamic = Option(id) };
        Root240 Case(string name) => name[0] switch
        {
            'k' => prior241[int.Parse(name[1..])],
            'b' when name != "band" => prior242[int.Parse(name[1..])],
            _ => root
        };
        if (args[0] == "screen")
        {
            var tasks = from id in args[1].Split(',').Select(int.Parse) from name in args[2].Split(',') select (id, name);
            var results = tasks.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(job =>
            {
                var (id, name) = job;
                var h = Case(name);
                var g = Carrier234(lab, h.MassShift);
                var plant = Plant238(lab, g, h.Variant);
                var ctrl = Control(id);
                var tech = Technique(ctrl);
                var policy = name == "slide" ? slide : name == "band" ? Special("75") : winner;
                var w = PhysicalBend239(h.Source);
                var until = h.Initial.Time + (name switch { "slide" or "band" => 22, "k13" => 12, _ => 5.0 });
                var run = RunReduced236(lab, plant, h.Initial, h.Station, h.Prefix, .01, until, w.Finish, h.Anchor,
                    live240: (s, d, r, f, t) => Drive240(plant, g.Base.Mass, policy, [], s, d, r, f, t, null, tech));
                var measure = Slides240(run.Motion.Where(x => x.Station >= w.Entry && x.Station <= w.NextExit));
                var tail = run.Motion.TakeLast(35).ToArray();
                return new
                {
                    id,
                    name,
                    ctrl.Dynamic,
                    until,
                    w.Finish,
                    run.Digest,
                    run.Stop,
                    run.End,
                    run.Commands,
                    run.MinimumGround,
                    run.MinimumBoundary,
                    measure,
                    speed = run.End.Velocity.Norm * 3.6,
                    rate = tail.Max(x => Math.Abs(x.RollRate)),
                    outward = tail.Max(x => Math.Abs(x.Outward)),
                    ctrl.Recoveries,
                    ctrl.BlindSpots,
                    ctrl.BlendChecks,
                    ctrl.BlendRejected,
                    ctrl.Fallbacks
                };
            }).ToArray();
            Save(PathFor("screen-" + args[3] + ".json.gz"), results, true);
            foreach (var group in results.GroupBy(r => r.id))
                Console.WriteLine(group.Key + " " + string.Join(" ", group.Select(r => $"{r.name}:" + (r.Stop.StartsWith("completed") ? $"OK{r.measure.Longest:F2}" : r.Stop == "clock horizon" ? $"T{r.speed:F1}" : $"X{r.speed:F1}"))));
            return;
        }
        object Measure(Root240 h, string key, int id, Policy240 spec, int bends, double mesh, bool details, bool serial)
        {
            var timing = new Timing241();
            var recovery = Control(id);
            var policy = spec with { Proposals = id < 0 ? 9 : 7 };
            var race = Run240(lab, h, policy, [], bends, mesh, details, serial, key == "band" ? 75 : null, Technique(recovery), timing);
            var run = race.Run;
            var model = Plant238(lab, Carrier234(lab, h.MassShift), h.Variant);
            CheckReduced238(lab, model, run, h.Station, mesh, race.Until, race.Destination, h.Anchor);
            var receipt = new Receipt239(h.Variant, h.Id, h.Source, h.Initial, h.Station, h.Anchor, mesh, race.Until, race.Destination,
                run.Commands, run.Digest, run.Stop, run.Station, run.MinimumBoundary, run.MinimumGround);
            double? settled = null;
            double continuous = 0;
            foreach (var x in run.Motion)
            {
                continuous = Stable243(x.Kph, x.RollRate, x.Roll, x.Outward, x.FrontNormal) ? continuous + x.Step : 0;
                if (continuous >= .30 - 1e-8) settled ??= x.Time - h.Initial.Time;
            }
            var row = new
            {
                key,
                h.Id,
                controller = id,
                recovery.Dynamic,
                recovery.Recoveries,
                recovery.BlendChecks,
                recovery.BlendRejected,
                recovery.BlindSpots,
                settled,
                lastStable = continuous >= .30 - 1e-8,
                fullDrive = run.Motion.Where(x => x.Drive >= .999).Sum(x => x.Step),
                run.MinimumGround,
                run.MinimumBoundary,
                mesh,
                bends,
                initial = h.Initial.Velocity.Norm * 3.6,
                end = run.End.Velocity.Norm * 3.6,
                full = run.Station >= race.Destination,
                stable = run.Motion.Any(x => x.Kph >= 30),
                peak = run.Motion.Select(x => x.Kph).DefaultIfEmpty().Max(),
                race.Row,
                race.LapSeconds,
                run.Cost,
                run.Energy,
                race.ProcessCpu,
                timing,
                recovery.Alerts,
                recovery.LongReviews,
                recovery.Fallbacks,
                windows = race.Windows.Select((w, i) => new
                {
                    w,
                    marker = TimeAt240(run, w.Finish),
                    straight = run.Motion.Where(x => x.Station >= (i == 0 ? h.Station : race.Windows[i - 1].NextExit) && x.Station < w.Entry).Select(x => (double?)x.Kph).Max(),
                    score = Summarize236(run.Motion, h.Initial.Time, h.Station, h.Initial.XY, run.MinimumBoundary, run.MinimumGround, run.Stop, w, 5).Score
                }).ToArray()
            };
            Save(PathFor("run-" + key + ".json.gz"), new
            {
                Receipt = receipt,
                Root = h,
                run.End,
                race.Failure,
                race.Decisions,

                Motion = details || key == "race" ? run.Motion : null
            }, true);
            Console.WriteLine($"{key} {run.Stop} {row.end:F1} {race.Row.Circuit4}");
            return row;
        }
        if (args[0] == "contact")
        {
            var a = Case238(lab, "standing-partial-launch");
            var g = Carrier234(lab);
            var model = Plant238(lab, g, root.Variant);
            var s = model.Map(g, a.Tape.Seed.State, a.Last);
            var steps = new List<object>();
            var run = RunReduced236(lab, model, s, a.Tape.Seed.Distance, a.Tape.Tape, .01, s.Time + a.Seconds, null,
                observed240: x => steps.Add(new { x.After.Time, x.Forces.Rotation!.FrontGap, x.Forces.FrontN, x.Forces.FyFront, x.After.FrontAirSeconds }));
            CheckReduced238(lab, model, run, a.Tape.Seed.Distance, .01, s.Time + a.Seconds, null);
            Save(PathFor("contact.json"), new { a.Id, run.Initial, run.Commands, run.Stop, run.Digest, run.MinimumBoundary, run.MinimumGround, steps });
            return;
        }

        Root240 Split(string file, double until)
        {
            var obj = Read199<JsonElement>(file);
            var h = obj.GetProperty("Root").Deserialize<Root240>(Json)!;
            var r = obj.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
            var plant = Plant238(lab, Carrier234(lab, h.MassShift), h.Variant);
            var prefix = r.Commands.Where(c => c.Requested < until - 1e-8).ToArray();
            var warm = RunReduced236(lab, plant, r.Initial, r.Station, prefix, .01, until, null, r.Anchor);
            if (warm.Stop != "clock horizon" || warm.End.Next != prefix.Length - 1 || prefix[^1].Time <= warm.End.Time)
                throw new InvalidDataException($"Missing queued command at {until}");
            return h with { Source = new(plant.Footprint(warm.End), warm.Station), Initial = warm.End, Station = warm.Station, Prefix = prefix };
        }
        if (args[0] == "drive")
        {
            foreach (var (key, start, length) in new[] { ("launch", 0d, 3.3), ("low", 2.84, 1.3), ("high", 4.64, 1.3), ("exit", 12.38, 1.5) })
            {
                var h = start == 0 ? root : Split(Prior("run-final-10.json.gz"), start);
                foreach (int id in new[] { 0, Final243 })
                {
                    var g = Carrier234(lab, h.MassShift);
                    var plant = Plant238(lab, g, h.Variant);
                    var ctrl = Control(id);
                    var tech = Technique(ctrl);
                    var frames = new List<object>();
                    double until = h.Initial.Time + length;
                    var run = RunReduced236(lab, plant, h.Initial, h.Station, h.Prefix, .01, until, null, h.Anchor,
                        live240: (s, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], s, d, r, f, t, null, tech),
                        observed240: x => frames.Add(Sample(x)));
                    CheckReduced238(lab, plant, run, h.Station, .01, until, null, h.Anchor);
                    var receipt = new Receipt239(h.Variant, h.Id, h.Source, h.Initial, h.Station, h.Anchor, .01, until, null,
                        run.Commands, run.Digest, run.Stop, run.Station, run.MinimumBoundary, run.MinimumGround);
                    Save(PathFor($"run-drive-{key}-{id}.json.gz"), new { id, ctrl.Dynamic, Root = h, Receipt = receipt, run.End, frames, run.Motion }, true);
                    Console.WriteLine($"{key} {id} {run.Stop} {run.End.Velocity.Norm * 3.6:F2} {run.Motion.Count(x => x.Drive >= .999)}");
                }
            }
            return;
        }

        if (args[0] == "verify")
        {
            foreach (var file in Directory.GetFiles(output, "run-*.json.gz").Order()) Replay240(lab, file);
            return;
        }
        if (args[0] == "final")
        {
            const int chosen = Final243;
            _ = Run240(lab, root, winner, [], 1, .01, false, technique: Technique(Control(chosen)));
            var rows = new List<object>{Measure(root,"race",chosen,winner,8,.01,false,true),
                Measure(root,"band",chosen,Special("75"),1,.01,true,true),
                Measure(root,"slide",chosen,slide,1,.01,true,true)};
            var common = Split(File243("track-M1-slide.json.gz"), 6.08);
            foreach (var id in new[] { -1, 0, chosen })
                rows.Add(Measure(common, "corner-" + id, id, slide, 1, .01, true, true));
            Save(PathFor("final.json"), rows);
            return;
        }

        if (args[0] == "known")
        {
            var rows = prior241.Concat(prior242).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select((h, i) =>
                Measure(h, $"prior-{i:00}", Final243, winner, 8, .01, false, false)).ToArray();
            Save(PathFor("known.json.gz"), rows, true);
            return;
        }
        if (args[0] == "paired")
        {
            var cases = ReadPlain214<Root240[]>(PathFor("sealed.json"));
            var jobs = from h in cases from id in new[] { 0, Final243 } select (h, id);
            var results = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(j =>
                Measure(j.h, j.h.Id + "-" + j.id, j.id, winner, 8, .01, false, false)).ToArray();
            Save(PathFor("paired.json.gz"), results, true);
            return;
        }

        if (args[0] == "profiles")
        {
            foreach (var key in new[] { "fresh-11-0", "fresh-11-10", "slide" })
            {
                var obj = Read199<JsonElement>(PathFor($"run-{key}.json.gz"));
                var h = obj.GetProperty("Root").Deserialize<Root240>(Json)!;
                var r = obj.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                var plant = Plant238(lab, Carrier234(lab, h.MassShift), h.Variant);
                var frames = new List<object>();
                var run = RunReduced236(lab, plant, r.Initial, r.Station, r.Commands, .01, r.Until, r.Finish, r.Anchor,
                    observed240: x => { if (x.After.Time - r.Initial.Time < 4.2) frames.Add(Sample(x)); });
                if (run.Digest != r.Digest) throw new InvalidDataException(key);
                Save(PathFor($"profile-{key}.json.gz"), frames, true);
            }
            return;
        }
        throw new ArgumentException(args[0]);
    }
}
