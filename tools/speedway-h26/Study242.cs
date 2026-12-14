using System.Text.Json;
using SharedWorldSpeedway;
namespace SpeedwayHandling;

internal static partial class Study191
{
    // Approximate travel during roll development plus the constant-acceleration stopping distance.
    // This score only informs the rider. The independent swept certificate remains authoritative.
    internal static double Pressure242(double outward, double inner, double outer, double reserve)
    {
        const double rollSeconds = .55, reserveMeters = 3;
        double side = Math.Abs(outward);
        double distance = outward > 0 ? outer : inner;
        double stopping = side * (rollSeconds + ReactionSeconds216) + side * side / (2 * Math.Max(2, reserve));
        return Smooth37((stopping + reserveMeters - distance) / 2) * Smooth37(side / 1.2);
    }

    internal static double Blend242(double speed, double outward, double width) =>
        Smooth37((speed - 4 + width + Math.Min(.5, Math.Abs(outward) * .25)) / (2 * width));

    private sealed record Choice242(double Time, double Steer, double Drive, double Score, double Ay, double Outward, double Ground);
    private sealed record Plan242(int Id, int Proposals, double Transport, double Floor, double Unwind, double Blend, double Trim = 0, double SteeringCost = 0, double Preview = 0, double Adapt = 0, bool Selective = false, double Lead = .24, double Rescue = 0, double GuardBelow = 1.53, bool ConditionalNine = false);
    private sealed class Recovery242
    {
        internal Plan244? DrivePlan { get; init; }
        internal Plan243? Dynamic { get; init; }
        internal int Recoveries, BlindSpots, BlendChecks, BlendRejected;
        internal Plan242? Plan { get; init; }
        internal int Fallbacks, Alerts, LongReviews;
        internal double GripEstimate;
        internal List<Choice242>? Costs { get; init; }
    }

    private static void Study242(string checkout, string output, string[] args)
    {
        var lab = MakeLinkLab40(checkout);
        string Prior(string path) => Source46(lab, 241, path);
        string PathFor(string file) => Path.Combine(output, file);
        var (root, _) = Seed240(lab, "standing");
        var winner = ReadPlain214<Policy240>(Source46(lab, 240, "race/winner.json"));
        var known = ReadPlain214<Root240[]>(Prior("sealed.json")).Select(h => h with
        { Variant = Model241(h.Variant, "M1", h.Variant.Game!.Grip) }).ToArray();
        int[] failed = [0, 1, 2, 3, 5, 6, 15, 20, 22, 23];
        if (args[0] == "freeze")
        {
            var cases = Enumerable.Range(0, 12).Select(i =>
            {
                double U(int radix) => Radical47(i + 593, radix);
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
                var start = new Root240($"blind-{i:00}", new(s, source.Distance + along), initial, source.Distance + along, root.Anchor, [], v, mass);
                if (i < 8) return start;
                double until = initial.Time + .49 + .14 * U(23);
                var warm = RunReduced236(lab, plant, initial, start.Station, [], .01, until, null, start.Anchor,
                    live240: (x, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], x, d, r, f, t, null));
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
            foreach (int i in failed)
            {
                var h = known[i];
                var old = Read199<JsonElement>(Prior($"track-{h.Id}-M1-1.json.gz")).GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                var g = Carrier234(lab, h.MassShift);
                var plant = Plant238(lab, g, h.Variant);
                var trace = new Recovery242 { Costs = [] };
                var technique = new Technique241(4, -6, false, 1, false) { Recovery = trace };
                var decisions = new List<Decision240>();
                var run = RunReduced236(lab, plant, h.Initial, h.Station, h.Prefix, .01, old.Until, old.Finish, h.Anchor, posture239: true,
                    live240: (s, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], s, d, r, f, t, decisions, technique));
                if (run.Digest != old.Digest || !old.Commands.SequenceEqual(run.Commands)) throw new InvalidDataException(h.Id);
                Save(PathFor($"loss-{i:00}.json.gz"), new { h.Id, run.Stop, run.Digest, run.Motion, decisions, trace.Costs }, true);
                Console.WriteLine($"{h.Id} {run.Stop} {run.End.Time}");
            }
            return;
        }

        Plan242[] plans =
        [
            new(1,7,1.3,0,0,0),
            new(2,7,2.4,0,0,0),
            new(3,7,1.3,0,0,.7),
            new(4,7,2.4,0,0,.7,2),
            new(5,7,0,0,0,.7),
            new(6,7,0,0,0,0),
            new(7,7,1.3,.055,.05,.7),
            new(8,7,1.3,.070,.08,.7),
            new(9,7,1.3,.065,.035,.7,1.5),
            new(10,9,1.3,.055,.05,.7),
            new(11,0,1.3,.055,.05,.7),
            new(12,7,1.3,.055,.04,.7,0,3),
            new(13,7,1.3,.055,.04,.7,0,9),
            new(14,7,1.3,.055,.04,.7,0,2,.12),
            new(15,7,1.3,.055,.04,.7,0,1,0,1),
            new(16,7,1.3,.055,.04,.7,0,4,0,1.3),
            new(17,7,1.3,.055,.04,.7,0,0,0,1.5),
            new(18,7,1.3,.075,.03,.7,0,1,.12),
            new(19,7,1.3,.085,.02,.7,0,0,.12),
            new(20,7,1.3,.07,.04,.7,0,0,.12,.8),
            new(21,7,1.3,.075,.04,.7,0,1,.12,1.4),
            new(22,7,1.3,.060,.04,.7,0,2,.12,1.1),
            new(23,9,1.3,.075,.04,.7,0,1,.12,1.4),
            new(24,0,1.3,.075,.04,.7,0,1,.12,1.4),
            new(25,7,1.3,.075,.04,.7,0,1,.12,1.4,true),
            new(26,9,1.3,.075,.04,.7,0,1,.12,1.4,true),
            new(27,0,1.3,.075,.04,.7,0,1,.12,1.4,true),
            new(28,7,1.3,.075,.04,.7,0,1,.12,1.4,true,.55,.25),
            new(29,7,1.3,.075,.04,.7,0,1,.12,1.4,true,.80,.1),
            new(30,7,1.3,.075,.04,.7,0,1,.12,1.4,true,GuardBelow:1.49,ConditionalNine:true),
        ];
        Policy240 Configure(Policy240 p, Plan242? plan) => p with { Proposals = plan is { Proposals: > 0 } ? plan.Proposals : 9 };
        Technique241 Technique(Recovery242 control) => new(4, -6, false, 1, false) { Recovery = control };
        if (args[0] == "screen")
        {
            var ids = args[1].Split(',').Select(int.Parse).ToArray();
            var cases = args[2].Split(',').Select(int.Parse).ToArray();
            var tasks = from id in ids from index in cases select (id, index);
            var results = tasks.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
            {
                var (id, index) = job;
                var h = known[index];
                var plan = plans.Single(x => x.Id == id);
                var controller = new Recovery242 { Plan = plan };
                var technique = Technique(controller);
                var g = Carrier234(lab, h.MassShift);
                var model = Plant238(lab, g, h.Variant);
                var timing = model.Timing = new Timing241();
                var policy = Configure(winner, plan);
                var until = h.Initial.Time + (args[3].StartsWith("compare") ? 31 : index is 0 or 20 ? 30 : index == 1 ? 21 : 6);
                var run = RunReduced236(lab, model, h.Initial, h.Station, h.Prefix, .01, until, null, h.Anchor, posture239: true,
                    live240: (s, d, r, f, t) => Drive240(model, g.Base.Mass, policy, [], s, d, r, f, t, null, technique));
                var last = run.Motion.TakeLast(35).ToArray();
                var end = last.Last();
                bool stable = run.Stop == "clock horizon" && last.Max(x => Math.Abs(x.RollRate)) < 1 &&
                    last.Max(x => Math.Abs(x.Outward)) < 3 && last.Min(x => x.Attitude239!.Ground) > .01;
                return new
                {
                    id,
                    index,
                    plan,
                    run.Stop,
                    run.Digest,
                    run.MinimumBoundary,
                    run.MinimumGround,
                    end,
                    stable,
                    timing,
                    run.Cost,
                    controller.Alerts,
                    controller.Fallbacks,
                    run.Commands
                };
            }).ToArray();
            Save(PathFor("screen-" + args[3] + ".json.gz"), results, true);
            foreach (var g in results.GroupBy(x => x.id))
                Console.WriteLine(g.Key + " " + string.Join(" ", g.Select(x => $"{x.index}:" + (x.stable ? "OK" : x.Stop == "clock horizon" ? "~" + Math.Round(x.end.Outward, 1) : "X" + Math.Round(x.end.Kph)))));
            return;
        }

        var selected = plans.Single(x => x.Id == int.Parse(args.ElementAtOrDefault(1) ?? "30"));
        var nominal = root with { Variant = Model241(root.Variant, "M1") };
        object Measure(Root240 h, string key, Plan242? plan, Policy240 spec, int bends, double mesh, bool details, bool serial)
        {
            var timing = new Timing241();
            var recovery = new Recovery242 { Plan = plan, Costs = details && bends == 1 ? [] : null };
            var policy = Configure(spec, plan);
            var race = Run240(lab, h, policy, [], bends, mesh, details, serial, key == "band" ? 75 : null, Technique(recovery), timing);
            var run = race.Run;
            var model = Plant238(lab, Carrier234(lab, h.MassShift), h.Variant);
            CheckReduced238(lab, model, run, h.Station, mesh, race.Until, race.Destination, h.Anchor);
            var receipt = new Receipt239(h.Variant, h.Id, h.Source, h.Initial, h.Station, h.Anchor, mesh, race.Until, race.Destination,
                run.Commands, run.Digest, run.Stop, run.Station, run.MinimumBoundary, run.MinimumGround);
            var row = new
            {
                key,
                h.Id,
                plan,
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
                recovery.Costs,
                Motion = details ? run.Motion : null
            }, true);
            Console.WriteLine($"{key} {run.Stop} {row.end:F1} {race.Row.Circuit4}");
            return row;
        }
        if (args[0] == "known")
        {
            var suffix = selected.Id == 25 ? "" : "-" + selected.Id;
            var rows = known.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select((h, i) =>
                Measure(h, $"known{suffix}-{i:00}", selected, winner, 8, .01, i is 2 or 20, false)).ToArray();
            Save(PathFor($"known{suffix}.json.gz"), rows, true);
            return;
        }
        if (args[0] == "blind")
        {
            var blind = ReadPlain214<Root240?[]>(PathFor("sealed.json"));
            var jobs = from h in blind where h != null from plan in new Plan242?[] { null, selected } select (h, plan);
            var rows = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(j =>
                Measure(j.h!, j.h!.Id + (j.plan == null ? "-base" : "-final"), j.plan, winner, 8, .01, false, false)).ToArray();
            Save(PathFor("blind.json.gz"), rows, true);
            return;
        }
        if (args[0] == "representative")
        {
            _ = Run240(lab, nominal, winner, [], 1, .01, false, technique: Technique(new()));
            var rows = new List<object>();
            rows.Add(Measure(nominal, "M6", null, winner, 8, .01, false, true));
            foreach (double mesh in Meshes238)
                rows.Add(Measure(nominal, $"final-{mesh * 1000}", selected, winner, 8, mesh, false, true));
            foreach (string key in new[] { "band", "slide" })
            {
                string name = key == "band" ? "75" : "slide";
                var policy = ReadPlain214<JsonElement>(Prior("races.json")).EnumerateArray().Single(x =>
                    x.GetProperty("key").GetString() == "M1-" + name).GetProperty("Row").GetProperty("Policy").Deserialize<Policy240>(Json)!;
                rows.Add(Measure(nominal, key, selected, policy, 1, .01, true, true));
            }
            Save(PathFor("representative.json"), rows);
            return;
        }
        if (args[0] == "verify")
        {
            foreach (var file in Directory.GetFiles(output, "run-*.json.gz").Order()) Replay240(lab, file);
            return;
        }

        if (args[0] == "contact")
        {
            var a = Case238(lab, "standing-partial-launch");
            var g = Carrier234(lab);
            var model = Plant238(lab, g, nominal.Variant);
            var s = model.Map(g, a.Tape.Seed.State, a.Last);
            var steps = new List<object>();
            var run = RunReduced236(lab, model, s, a.Tape.Seed.Distance, a.Tape.Tape, .01, s.Time + a.Seconds, null,
                observed240: x => steps.Add(new { x.After.Time, x.Forces.Rotation!.FrontGap, x.Forces.FrontN, x.Forces.FyFront, x.After.FrontAirSeconds }));
            CheckReduced238(lab, model, run, a.Tape.Seed.Distance, .01, s.Time + a.Seconds, null);
            Save(PathFor("contact.json"), new { a.Id, run.Initial, run.Commands, run.Stop, run.Digest, run.MinimumBoundary, run.MinimumGround, steps });
            return;
        }
        if (args[0] == "profiles")
        {
            foreach (var key in new[] { "M6", "final-10" })
            {
                var old = Read199<JsonElement>(PathFor($"run-{key}.json.gz")).GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                var model = Plant238(lab, Carrier234(lab), old.Variant);
                var run = RunReduced236(lab, model, old.Initial, old.Station, old.Commands, old.Mesh, old.Until, old.Finish, old.Anchor, posture239: true);
                if (run.Digest != old.Digest) throw new InvalidDataException(key);
                Save(PathFor($"profile-{key}.json.gz"), run.Motion, true);
            }
            return;
        }
        throw new ArgumentException(args[0]);
    }
}
