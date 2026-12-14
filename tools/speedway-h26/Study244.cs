using System.Text.Json;
using StateR = SpeedwayHandling.ReducedPlant236.State;
using SharedWorldSpeedway;
using CoreSim.PhysicalSpace;
namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Study244(string checkout, string output, string[] args)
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
                double U(int radix) => Radical47(i + 1229, radix);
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
                var start = new Root240($"hold-{i:00}", new(s, source.Distance + along), initial, source.Distance + along, root.Anchor, [], v, mass);
                if (i < 8) return start;
                double until = initial.Time + (i < 10 ? 3.1 + .6 * U(23) : 1.15 + .45 * U(23));
                var prep = Technique(new() { Plan = Base243, Dynamic = Frozen244 });
                var warm = RunReduced236(lab, plant, initial, start.Station, [], .01, until, null, start.Anchor,
                    live240: (x, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], x, d, r, f, t, null, prep));
                CheckReduced238(lab, plant, warm, start.Station, .01, until, null, start.Anchor);
                Save(PathFor($"prep-{i}.json.gz"), new { start, until, warm.Commands, warm.Digest, warm.End, warm.Stop, warm.Station, warm.MinimumBoundary, warm.MinimumGround }, true);
                return warm.Stop != "clock horizon" || warm.End.Velocity.Norm < .5 ? null :
                    start with { Source = new(plant.Footprint(warm.End), warm.Station), Initial = warm.End, Station = warm.Station, Prefix = warm.Commands };
            }).ToArray();
            if(cases.Any(x=>x is null)) throw new InvalidDataException("Failed preparation");
            Save(PathFor("sealed.json"), cases);
            Console.WriteLine($"prepared {cases.Count(x => x != null)} / 12");
            return;
        }


        throw new ArgumentException(args[0]);
    }

    private static readonly Plan243 Frozen244 = new(Final243,1,0,2,.25,.35,ReleaseLead:.25,Traction:true);
}
