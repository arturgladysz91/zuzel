using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;
using V241 = SpeedwayHandling.ReducedPlant236.Variant237;
using Shoe = SpeedwayHandling.ReducedPlant236.Shoe241;
using Load = SpeedwayHandling.ReducedPlant236.LoadResponse238;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static ReducedPlant236.Parameters GameParameters241(ReducedPlant236.Parameters p, ReducedPlant236.Reduction241? game)
    {
        if (game is null) return p;
        if (!(game.Grip >= .87 && game.Grip <= 1)) throw new ArgumentOutOfRangeException(nameof(game));
        return p with { Friction = p.Friction * game.Grip, RiderSpring = game.Soft ? .8 * p.RiderSpring : p.RiderSpring };
    }

    private static V241 Model241(V241 source, string id, double grip = 1)
    {
        var shoe = id switch
        {
            "B" => Shoe.Disabled,
            "D" => Shoe.Longitudinal,
            "M1" or "M3" or "M4" => Shoe.Effective,
            _ => Shoe.Existing
        };
        var variant = source with { Id = id, Game = new(shoe, id is "M2" or "M3" or "M4", grip, id == "soft") };
        return id switch
        {
            "M4" or "pitch" => variant with { Load = Load.DynamicPitch, CoupledPitch239 = false },
            "M5" => variant with { Load = Load.Legacy, CoupledPitch239 = false },
            "axle" => variant with { Load = Load.SeparateAxles, CoupledPitch239 = false },
            "D" => variant with { FootFriction = ReducedPlant236.BootFriction238.AlongOnly },
            "M0" or "M1" or "M2" or "M3" or "B" or "soft" => variant,
            _ => throw new ArgumentException(id)
        };
    }

    private sealed class Technique241(double until, double gain, bool ramp, int stride, bool flat)
    {
        internal Recovery242? Recovery { get; init; }
        public double Until => until;
        public double Gain => gain;
        public bool Ramp => ramp;
        private Vec215 last;
        private int index;
        internal Vec215 Posture(Vec215 request, ReducedPlant236.State delayed)
        {
            if (index++ % stride == 0 || Math.Abs(delayed.RollRate) > .8)
                last = flat ? new(.035, request.Y, 0) : request;
            return last;
        }
    }

    private static void Study241(string checkout, string output, string[] args)
    {
        var lab = MakeLinkLab40(checkout);
        string Prior(string path) => Source46(lab, 240, path);
        var (root, tune) = Seed240(lab, "standing");
        var winner = ReadPlain214<Policy240>(Prior("race/winner.json"));
        var held = ReadPlain214<JsonElement>(Prior("holdouts/frozen.json")).GetProperty("Roots").Deserialize<Root240[]>(Json)!;
        string[] models = ["M0", "B", "M1", "D", "M2", "soft", "M3", "M4", "pitch", "M5", "axle"];
        string PathFor(string file) => Path.Combine(output, file);
        if (args[0] == "freeze")
        {
            var cases = Enumerable.Range(0, 24).Select(i =>
            {
                double U(int radix) => Radical47(i + 317, radix);
                double mass = (U(2) - .5) * 13, grip = 1 - .09 * U(29);
                var g = Carrier234(lab, mass);
                var v = Model241(root.Variant, "M0", grip);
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
                var start = new Root240($"new-{i:00}", new(s, source.Distance + along), initial, source.Distance + along, root.Anchor, [], v, mass);
                if (i < 16) return start;
                double until = initial.Time + .49 + .14 * U(23);
                var warm = RunReduced236(lab, plant, initial, start.Station, [], .01, until, null, start.Anchor,
                    live240: (x, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], x, d, r, f, t, null));
                CheckReduced238(lab, plant, warm, start.Station, .01, until, null, start.Anchor);
                Save(PathFor($"prep-{i}.json.gz"), new { start, until, warm.Commands, warm.Digest, warm.End, warm.Stop, warm.Station, warm.MinimumBoundary, warm.MinimumGround }, true);
                return warm.Stop != "clock horizon" || warm.End.Velocity.Norm < .5 ? null :
                    start with { Source = new(plant.Footprint(warm.End), warm.Station), Initial = warm.End, Station = warm.Station, Prefix = warm.Commands };
            }).ToArray();
            Save(PathFor("sealed.json"), cases);
            Console.WriteLine($"prepared {cases.Count(x => x != null)} / 24");
            return;
        }

        if (args[0] == "mechanics")
        {
            var g = Carrier234(lab);
            var window = Original229(lab, "recovery", "recovery-21").Trial.Window;
            var rows = new List<object>();
            foreach (string id in new[] { "established-powered-slide","held-boot-load","standing-full-launch","standing-partial-launch",
                "front-unload","front-load-recovery","positive-steer-pair","negative-countersteer","80-kph-full-drive",
                "80-kph-partial-drive","80-kph-closed-throttle","early-forward","early-forward-reference","slide-initiation","exit-acceleration" })
            {
                var input = Case238(lab, id);
                var tape = input.Tape;
                var exact = Replay238(lab, g, input);
                var digest = Digest46(lab, g, tape.Clock, exact);
                if (!SameMotion46(tape.Expected, digest)) throw new InvalidDataException(id);
                var profile = RecordC236(lab, g, exact.Motion.Flight, tape.Seed, window, 1).Profile;
                foreach (string m in models.Concat(["dry87"]))
                {
                    var v = m == "dry87" ? Model241(root.Variant, "M0", .87) : Model241(root.Variant, m);
                    var plant = Plant238(lab, g, v);
                    var s = plant.Map(g, tape.Seed.State, input.Last);
                    double until = s.Time + input.Seconds;
                    double gap = -1, maxAir = 0, power = 0, force = 0;
                    var run = RunReduced236(lab, plant, s, tape.Seed.Distance, tape.Tape, .01, until, null, observed240: x =>
                    {
                        var f = x.Forces;
                        gap = Math.Max(gap, f.Rotation!.FrontGap);
                        maxAir = Math.Max(maxAir, x.After.FrontAirSeconds);
                        power = Math.Max(power, Math.Abs(f.RiderPower));
                        force = Math.Max(force, f.RiderForce.Norm);
                        if (f.FrontN == 0 && f.FyFront != 0 || f.Rotation.BootGap >= 0 && f.Rotation.BootNormal != 0 ||
                            f.Rotation.BootDissipation < -1e-8 || power > 350.00001 || force > 700.00001)
                            throw new InvalidDataException(id + m);
                    });
                    CheckReduced238(lab, plant, run, tape.Seed.Distance, .01, until, null);
                    var err = Errors(Responses(profile, run.Motion, s.Time));
                    rows.Add(new
                    {
                        id,
                        m,
                        v,
                        exact = digest,
                        run.Stop,
                        run.Digest,
                        run.MinimumBoundary,
                        run.MinimumGround,
                        run.Energy,
                        seconds = run.End.Time - s.Time,
                        gap,
                        maxAir,
                        power,
                        force,
                        err,
                        impulse = run.Motion.Sum(x => x.BootNormal * x.Step),
                        run.Cost,
                        run.End
                    });
                }
                Console.WriteLine(id);
            }
            Save(PathFor("mechanics.json.gz"), rows, true);
            return;
        }

        if (args[0] == "low")
        {
            var plans = new (double Until, double Gain, bool Ramp)[] { (-1,0,false),(0,0,false),(2,-2,false),
                (4,-2,false),(4,-4,false),(4,-6,false),(4,0,false),(6,-4,true),(6,-4,false),(6,-2,true),(6,-8,true) };
            var jobs = from m in new[] { "M0", "M1", "M2", "M3", "D", "M5" }
                       from i in Enumerable.Range(0, plans.Length)
                       from h in held
                       select (m, i, h);
            var results = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
            {
                var (m, i, h) = job;
                var (until, gain, ramp) = plans[i];
                var g = Carrier234(lab, h.MassShift);
                var plant = Plant238(lab, g, Model241(h.Variant, m));
                var tech = i == 0 ? null : new Technique241(until, gain, ramp, 1, false);
                var run = RunReduced236(lab, plant, h.Initial, h.Station, h.Prefix, .01, h.Initial.Time + 3.5, h.Station + 12, h.Anchor,
                    live240: (x, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], x, d, r, f, t, null, tech));
                CheckReduced238(lab, plant, run, h.Station, .01, h.Initial.Time + 3.5, h.Station + 12, h.Anchor);
                return new
                {
                    m,
                    i,
                    h.Id,
                    until,
                    gain,
                    ramp,
                    run.Stop,
                    run.Digest,
                    run.MinimumGround,
                    run.MinimumBoundary,
                    speed = run.End.Velocity.Norm * 3.6,
                    run.End.Roll,
                    run.End.RollRate,
                    run.Cost,
                    windows = new[] { 2, 4, 6 }.Select(v => run.Motion.FirstOrDefault(x => x.Kph >= 3.6 * v)).ToArray(),
                    trace = i == 0 && m == "M0" ? run.Motion.Where((_, j) => j % 6 == 0).ToArray() : null
                };
            }).ToArray();
            Save(PathFor("low.json.gz"), results, true);
            foreach (var group in results.GroupBy(r => r.m))
                Console.WriteLine(group.Key + " " + string.Join(",", group.GroupBy(x => x.i).Select(a => a.Count(x => x.Stop.StartsWith("completed")))));
            return;
        }

        Root240 Change(Root240 h, string m) => h with { Variant = Model241(h.Variant, m, h.Variant.Game?.Grip ?? 1) };
        Technique241? Control(int plan) => plan switch
        {
            0 => null,
            1 => new(4, -6, false, 1, false),
            2 => new(4, -6, false, 1, true),
            3 => new(4, -6, false, 3, true),
            4 => new(4, -6, false, 3, false),
            _ => throw new ArgumentException()
        };
        Policy240 Get(string path) => Read199<JsonElement>(Prior(path + ".json.gz")).GetProperty("Row")
            .GetProperty("Policy").Deserialize<Policy240>(Json)!;
        Policy240 Tune(string name) => name switch
        {
            "60" => Get("campaign/band-65-37") with { Tune = Get("campaign/band-65-37").Tune with { CornerKph = 60, StraightKph = 70 } },
            "65" => Get("campaign/band-65-37"),
            "70b" => Get("campaign/band-70-18"),
            "70" => Get("campaign/band-70-42"),
            "75" => Get("frontier/frontier-75-37"),
            "75b" => Get("frontier/frontier-75-14"),
            "80" => Get("frontier/frontier-75-37") with { Tune = Get("frontier/frontier-75-37").Tune with { CornerKph = 80, StraightKph = 89 } },
            "slide" => Get("campaign/slide-09"),
            "lean" => winner with { Proposals = 7 },
            _ => winner
        };
        if (args[0] == "screen")
        {
            var plans = new[]{ ("race",0),("race",1),("race",2),("race",3),("race",4),("lean",1),
                ("60",1),("65",1),("70",1),("75",1),("75b",1),("slide",1) };
            var jobs = from m in new[] { "M0", "M1", "D", "M2", "M3", "M5" } from plan in plans select (m, plan);
            var results = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
            {
                var (m, (name, i)) = job;
                var timing = new Timing241();
                var p = Tune(name);
                var r = Run240(lab, Change(root, m), p, [], 1, .01, false, qualifyKph: name == "75b" ? 75 : double.TryParse(name, out double k) ? k : null,
                    technique: Control(i), timing: timing);
                CheckReduced238(lab, Plant238(lab, Carrier234(lab), r.Root.Variant), r.Run, root.Station, .01, r.Until, r.Destination, root.Anchor);
                return new { m, name, i, r.Row, r.Run.Cost, r.Run.Energy, r.Failure, timing };
            }).ToArray();
            Save(PathFor("screen.json.gz"), results, true);
            return;
        }
        if (args[0] == "support")
        {
            var trials = from h in held.Take(12).Prepend(root) from m in new[] { "M0", "M1", "M3" } from gap in new[] { 1, .003, 0, -.001 } select (h, m, gap);
            var rows = trials.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
            {
                var (h, m, gap) = job;
                var g = Carrier234(lab, h.MassShift);
                var plant = Plant238(lab, g, Change(h, m).Variant);
                var s = h.Initial;
                double lo = 0, hi = 1;
                for (int n = 0; n < 28; n++)
                {
                    double q = (lo + hi) * .5;
                    if (plant.Probe238(Set(q)).Rotation!.BootGap > gap) lo = q; else hi = q;
                }
                ReducedPlant236.State Set(double q) => s with
                {
                    Extra = s.Extra!.Value with { FootExtension = q },
                    Active = s.Active with { LeftFoot = q }
                };
                var initial = Set(lo);
                var tech = Control(1);
                var run = RunReduced236(lab, plant, initial, h.Station, [], .01, 3.5, h.Station + 12, h.Anchor,
                    live240: (x, d, r, f, t) =>
                    {
                        var command = Drive240(plant, g.Base.Mass, winner, [], x, d, r, f, t, null, tech);
                        return command with { LeftFoot = x.Time < lab.Fixture.Release ? lo : 0 };
                    });
                CheckReduced238(lab, plant, run, h.Station, .01, 3.5, h.Station + 12, h.Anchor);
                return new
                {
                    m,
                    h.Id,
                    gap,
                    extension = lo,
                    actual = plant.Probe238(initial).Rotation!.BootGap,
                    run.Stop,
                    run.Digest,
                    run.MinimumBoundary,
                    run.MinimumGround,
                    peak = run.Motion.Max(x => x.BootNormal),
                    impulse = run.Motion.Sum(x => x.Step * x.BootNormal),
                    pre = run.Motion.LastOrDefault(x => x.Time <= lab.Fixture.Release),
                    run.Commands,
                    run.End
                };
            }).ToArray();
            Save(PathFor("support.json.gz"), rows, true);
            return;
        }

        if (args[0] == "verify")
        {
            foreach (var file in Directory.GetFiles(output, "track-*.json.gz").Order())
                Replay240(lab, file);
            return;
        }
        object Trial(string key, Root240 h, string m, string name, int i, int count, double mesh, bool save, bool motion)
        {
            var timing = new Timing241();
            var policy = Tune(name);
            var gc = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
            var pause = GC.GetTotalPauseDuration();
            var r = Run240(lab, Change(h, m), policy, [], count, mesh, false, true, name == "80" ? 80 : null, Control(i), timing);
            var pauses = (GC.GetTotalPauseDuration() - pause).TotalSeconds;
            var collections = gc.Select((n, j) => GC.CollectionCount(j) - n).ToArray();
            var run = r.Run;
            CheckReduced238(lab, Plant238(lab, Carrier234(lab, h.MassShift), r.Root.Variant), run, h.Station, mesh, r.Until, r.Destination, h.Anchor);
            var trace = run.Motion;
            var first = r.Windows[0];
            double? Peak(double start, double end) => trace.Where(x => x.Station >= start && x.Station < end).Select(x => (double?)x.Kph).Max();
            var straight = r.Windows.Select((w, j) => Peak(j == 0 ? h.Station : r.Windows[j - 1].NextExit, w.Entry)).ToArray();
            double distance = 0;
            var acceleration = new Dictionary<int, double[]>();
            var prev = h.Initial.XY;
            foreach (var x in trace)
            {
                var point = new Vec214(x.X, x.Y);
                distance += (point - prev).Norm;
                prev = point;
                foreach (int v in new[] { 10, 20, 40, 60, 80 })
                    if (x.Kph >= v) acceleration.TryAdd(v, [x.Time - h.Initial.Time, distance]);
            }
            var serialization = Stopwatch.StartNew();
            if (save)
            {
                var receipt = new Receipt239(r.Root.Variant, h.Id, h.Source, h.Initial, h.Station, h.Anchor, mesh, r.Until, r.Destination,
                    run.Commands, run.Digest, run.Stop, run.Station, run.MinimumBoundary, run.MinimumGround);
                Save(PathFor("track-" + key + ".json.gz"), new
                {
                    Receipt = receipt,
                    r.Root,
                    run.End,
                    r.Windows,
                    r.Failure,
                    Motion = motion ? trace : null
                }, true);
            }
            serialization.Stop();
            var row = new
            {
                key,
                m,
                name,
                i,
                count,
                mesh,
                r.Row,
                r.LapSeconds,
                run.Cost,
                run.Energy,
                r.ProcessCpu,
                timing,
                collections,
                pauses,
                write = serialization.Elapsed.TotalSeconds,
                run.MinimumBoundary,
                run.MinimumGround,
                initialKph = h.Initial.Velocity.Norm * 3.6,
                endKph = run.End.Velocity.Norm * 3.6,
                stable = trace.Any(x => x.Kph >= 30),
                acceleration,
                distance,
                firstWindow = r.Row.Score.PeakKph,
                startStraight = straight[0],
                ordinary = straight.Skip(1),
                whole = trace.Select(x => (double?)x.Kph).Max(),
                full = run.Station >= r.Destination,
                markers = r.Windows.Select(w => TimeAt240(run, w.Finish)),
                bends = r.Windows.Select(w => Summarize236(trace, h.Initial.Time, h.Station, h.Initial.XY, run.MinimumBoundary,
                    run.MinimumGround, run.Stop, w, 5).Score).ToArray()
            };
            Console.WriteLine($"{key} {run.Stop} {r.Row.Circuit4} {run.Cost.Wall:F2}");
            return row;
        }
        if (args[0] == "linked")
        {
            var jobs = from m in new[] { "M0", "M1", "M2", "M3" } from name in new[] { "80", "race", "lean" } select (m, name);
            var rows = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(x =>
                Trial(x.m + "-" + x.name, root, x.m, x.name, 1, x.name == "80" ? 1 : 2, .01, true, false)).ToArray();
            Save(PathFor("linked.json"), rows);
            return;
        }
        if (args[0] == "race")
        {
            _ = Trial("warm", root, "M0", "race", 0, 2, .01, false, false);
            var rows = new List<object>();
            foreach (var (m, n, i) in new[]{("M0","race",0),("M0","race",1),("M1","race",1),("M2","race",1),
                ("M3","race",1),("M1","race",4),("M1","lean",1)})
                foreach (double dt in (m == "M1" && i == 1 && n == "race") || (m == "M0" && i == 0) ? Meshes238 : new[] { .01 })
                    rows.Add(Trial($"{m}-{n}-{i}-{dt * 1000}", root, m, n, i, 8, dt, true, dt == .01 && i <= 1));
            foreach (string n in new[] { "75", "slide" })
                rows.Add(Trial("M1-" + n, root, "M1", n, 1, 1, .01, true, true));
            Save(PathFor("races.json"), rows);
            return;
        }
        if (args[0] == "transfer")
        {
            var set = ReadPlain214<Root240?[]>(PathFor("sealed.json"));
            var jobs = from h in set where h != null from arm in new[] { ("M0", 0), ("M0", 1), ("M1", 1) } select (h, arm);
            var rows = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(x =>
                Trial(x.h!.Id + "-" + x.arm.Item1 + "-" + x.arm.Item2, x.h, x.arm.Item1, "race", x.arm.Item2, 8, .01, true, false)).ToArray();
            Save(PathFor("transfer.json.gz"), rows, true);
            return;
        }
        if (args[0] == "four")
        {
            using var proc = Process.GetCurrentProcess();
            _ = Run240(lab, Change(root, "M1"), winner, [], 2, .01, false, technique: Control(1));
            var jobs = new[] { root, root, root, root };
            var p = proc.TotalProcessorTime;
            var sw = Stopwatch.StartNew();
            var runs = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(h =>
                Run240(lab, Change(h, "M1"), winner, [], 8, .01, false, technique: Control(1))).ToArray();
            sw.Stop();
            Save(PathFor("independent.json"), new
            {
                wall = sw.Elapsed.TotalSeconds,
                cpu = (proc.TotalProcessorTime - p).TotalSeconds,
                runs = runs.Select(r => new { r.Row, r.Run.Cost })
            });
            return;
        }

        if (args[0] == "profile")
        {
            _ = Trial("warm", root, "M1", "race", 1, 2, .01, false, false);
            var results = new List<object>();
            foreach (double mesh in Meshes238)
                results.Add(Trial($"opt-{mesh * 1000}", root, "M1", "race", 1, 8, mesh, false, false));
            results.Add(Trial("seven", root, "M1", "lean", 1, 8, .01, false, false));
            foreach (string m in new[] { "M0", "M1", "M2", "M3" })
                results.Add(Trial("second70-" + m, root, m, "70b", 1, 1, .01, true, false));
            Save(PathFor("optimized.json"), results);
            return;
        }
        if (args[0] == "tapes")
        {
            var results = new List<object>();
            foreach (string name in new[] { "race/winner-0.010", "campaign/slide-09", "frontier/frontier-75-37" })
            {
                var old = Read199<JsonElement>(Prior(name + ".json.gz"));
                var receipt = old.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                foreach (string m in new[] { "M0", "M1", "D", "M2", "M3" })
                {
                    var model = Plant238(lab, Carrier234(lab), Model241(receipt.Variant, m));
                    var run = RunReduced236(lab, model, receipt.Initial, receipt.Station, receipt.Commands, receipt.Mesh, receipt.Until, receipt.Finish, receipt.Anchor);
                    CheckReduced238(lab, model, run, receipt.Station, receipt.Mesh, receipt.Until, receipt.Finish, receipt.Anchor);
                    if (m == "M0" && run.Digest != receipt.Digest) throw new InvalidDataException(name);
                    results.Add(new
                    {
                        name,
                        m,
                        run.Stop,
                        run.Digest,
                        run.MinimumBoundary,
                        run.MinimumGround,
                        run.Station,
                        run.End,
                        run.Energy,
                        run.Cost,
                        slide = Slides240(run.Motion),
                        impulse = run.Motion.Sum(x => x.BootNormal * x.Step)
                    });
                }
            }
            Save(PathFor("tapes.json"), results);
            return;
        }

        if (args[0] == "direction")
        {
            // Fixed roots and fixed commands isolate drive, grip and posture over the same short interval.
            var g = Carrier234(lab);
            var results = new List<object>();
            foreach (string id in new[] { "standing-full-launch", "80-kph-full-drive", "established-powered-slide" })
                foreach (double grip in new[] { .87, 1.0 })
                    foreach (double drive in new[] { 0, .5, 1.0 })
                        foreach (double posture in new[] { 0, .10 })
                        {
                            var a = Case238(lab, id);
                            var plant = Plant238(lab, g, Model241(root.Variant, "M1", grip));
                            var s = plant.Map(g, a.Tape.Seed.State, a.Last);
                            var prefix = a.Tape.Tape.TakeWhile(t => t.Requested < s.Time - 1e-10).ToArray();
                            var cmd = Command238(s.Active.Bike.SteeringRadians, drive, new(posture, s.Active.Target.Y, s.Active.Target.Z), s.Active.LeftFoot);
                            Activation215[] commands = [.. prefix, new(s.Time, s.Time + ReactionSeconds216, cmd)];
                            double until = s.Time + (id == "standing-full-launch" ? .43 : .20);
                            var steps = new List<object>();
                            var run = RunReduced236(lab, plant, s, a.Tape.Seed.Distance, commands, .01, until, null, observed240: x =>
                            {
                                var f = x.Forces;
                                steps.Add(new
                                {
                                    x.After.Time,
                                    f.FrontN,
                                    f.RearN,
                                    f.Rotation!.FrontGap,
                                    f.Details238!.RearCapacity,
                                    f.FxRear,
                                    f.FyRear,
                                    f.RearSlip,
                                    f.FyFront,
                                    f.TyreWatts,
                                    f.Tangent,
                                    f.Curvature,
                                    f.EngineRpm,
                                    f.ClutchTorque
                                });
                            });
                            CheckReduced238(lab, plant, run, a.Tape.Seed.Distance, .01, until, null);
                            results.Add(new { id, grip, drive, posture, commands, run.Digest, run.Stop, run.Energy, run.End, steps });
                        }
            Save(PathFor("direction.json.gz"), results, true);
            return;
        }
        throw new ArgumentException(args[0]);
    }
}
