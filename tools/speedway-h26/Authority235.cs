using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private const double ForkTime235 = 29.233833939820798;
    private static readonly double[] Horizons235 = [.25, .50, 1, 2];

    private sealed record Control235(string Id, Tape48 Tape, CanonicalRun46 Run);
    private sealed record Probe235(string Id, Command215 Command, Start47 Root, double? Band = null,
        string? Pair = null, int Sign = 0);
    private sealed record Interval235(double Horizon, bool Reached, double Time, double Station, double Kph,
        double InwardRadians, double MeanLoad, double MeanReserve, double MeanYawMoment, double MeanRollMoment,
        double MeanCurvature, double MaxActuatorForce, double MaxAbsActuatorPower, double Boundary, double Ground);

    private static void Study235(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        var g = Carrier234(lab);
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window;
        var controls = Controls235(lab, g);
        switch (arguments.FirstOrDefault())
        {
            case "causal": Causal235(lab, g, w, controls, output); break;
            case "sport": Sport235(lab, g, w, controls, output); break;
            case "recourse": Recourse235(lab, g, w, controls[0], output); break;
            case "trim": Recourse235(lab, g, w, controls[0], output, trim: true); break;
            case "early": Early235(lab, g, w, controls[0], output); break;
            default: throw new ArgumentException("Expected causal, sport, recourse, trim or early.");
        }
    }

    private static Control235[] Controls235(Lab38 lab, Geometry215 g)
    {
        var inputs = new[] { (Id: "B-100-0", Path: Source46(lab, 232, "speed/B/B-100-0-commands.json.gz")) }
            .Concat(FailedApproaches234().Select(id => (Id: id, Path: Source234(lab, $"recourse/tapes/{id}.json.gz"))));
        return inputs.Select(x =>
        {
            var tape = Tape234(x.Path);
            var run = Replay48(lab, g, tape);
            var digest = Digest46(lab, g, tape.Clock, run);
            if (tape.Expected.Ground != digest.Ground || tape.Expected.Boundary != digest.Boundary)
                throw new InvalidDataException($"Swept minima changed for {x.Id}.");
            return new Control235(x.Id, tape, run);
        }).ToArray();
    }

    private static void Causal235(Lab38 lab, Geometry215 g, Window48 w, Control235[] controls, string output)
    {
        foreach (string folder in new[] { "controls", "factorial", "intermediate", "envelope" })
            Directory.CreateDirectory(Path.Combine(output, folder));
        var successful = controls[0];
        var fast = controls[1];
        var root = Review234(successful.Run, successful.Tape, ForkTime235);
        Activation215 Request(Control235 x) => x.Tape.Tape.Single(a => Math.Abs(a.Requested - ForkTime235) < 1e-10);
        var good = Request(successful).Command;
        var bad = Request(fast).Command;
        var audit = controls.Select(x =>
        {
            var fork = Review234(x.Run, x.Tape, ForkTime235);
            if (root.Seed != fork.Seed || !root.Queue.SequenceEqual(fork.Queue) ||
                Hash46<Forces215?>([root.Last]) != Hash46<Forces215?>([fork.Last]))
                throw new InvalidDataException($"Unmatched historical fork in {x.Id}.");
            var folder = Path.Combine(output, "controls");
            var flight = x.Run.Motion.Flight;
            var at = flight.Steps.First(s => s.Before.Time >= ForkTime235 && s.Before.Command == Request(x).Command);
            var digest = Digest46(lab, g, x.Tape.Clock, x.Run);
            Save(Path.Combine(folder, x.Id + ".json.gz"), new { x.Tape, CommandOnly = true, digest,
                Profile = Profile235(lab, g, flight, 5), PitchIntegrals = PitchIntegrals235(flight, fork.Seed.State),
                History = x.Tape.Tape.Where(a => a.Requested >= ForkTime235),
                Rejection = DescribeRejection45(g, x.Run.Rejected) }, true);
            return new { x.Id, Exact = true, Request = Request(x), Activated = at.Before,
                fork.Seed, fork.Last, Pending = fork.Queue.Skip(fork.Seed.State.Next), digest };
        }).ToArray();
        var rest = NominalSupport216.PassiveEquilibrium(g, lab.Fixture.Rest(g, NominalSupport216), Gravity216);
        var steady = lab.Engine(g).Step(rest, [], .0025);
        Save(Path.Combine(output, "fork.json"), new { ForkTime235, Root = root.Seed, Active = root.Seed.State.Command,
            Pending = root.Queue.Skip(root.Seed.State.Next), PriorForces = root.Last, Entry = w.Entry,
            Geometry = g.Base, Gravity216, Actuator215.Limited, ReactionSeconds216,
            Static = Sample235(lab, g, steady, 0), Controls = audit });
        var factorial = Enumerable.Range(0, 8).Select(i =>
        {
            bool d = (i & 4) != 0, s = (i & 2) != 0, p = (i & 1) != 0;
            return new Probe235($"D{(d ? 1 : 0)}S{(s ? 1 : 0)}P{(p ? 1 : 0)}",
                bad with { Bike = new(s ? good.Bike.SteeringRadians : bad.Bike.SteeringRadians,
                    d ? bad.Bike.Drive : good.Bike.Drive), Target = bad.Target with { X = p ? good.Target.X : bad.Target.X } }, root);
        }).Append(new("historical-success-all-axes", good, root)).ToArray();
        RunProbes("factorial", factorial, .50);
        var intermediate = Enumerable.Range(0, 60).Select(i =>
        {
            double u = Radical47(i + 1, 3), v = Radical47(i + 1, 5);
            return new Probe235($"intermediate-{i:00}", bad with { Bike = new((float)(-.035 + .10 * u),
                new[] { .25f, .50f, .75f, .90f, 1f }[i % 5]), Target = bad.Target with { X = bad.Target.X + (.22 - bad.Target.X) * v } }, root);
        }).ToArray();
        RunProbes("intermediate", intermediate, .50);

        var bands = new[] { 90, 100, 105, 110, 115, 120 };
        var nominalTape = Tape234(Source234(lab, "runtime/C-runtime.json.gz"));
        var nominal = Replay48(lab, g, nominalTape);
        var sources = new[] { new Control235("C-nominal", nominalTape, nominal), successful,
            controls[1], controls[2], controls[3], controls[4] };
        var envelope = bands.SelectMany((band, group) =>
        {
            var source = sources[group];
            var f = source.Run.Motion.Flight;
            int ix = Reviews48(source.Run, source.Tape.Clock).Where(i => f.Distances[i] >= w.Exit &&
                f.Distances[i] < w.Entry).MinBy(i => Math.Abs(Speed38(f.Steps[i].After, g) - band));
            var at = AtReview48(source.Run, source.Tape.Clock, ix);
            var original = at.Seed.State.Command;
            Save(Path.Combine(output, "envelope", $"root-{band}.json"), new { Band = band, Source = source.Id,
                at.Seed, at.Last, Pending = at.Queue.Skip(at.Seed.State.Next), Requested = original,
                Kph = Speed38(at.Seed.State, g), BendRemaining = w.Entry - at.Seed.Distance,
                Outer = Outer231(lab, g, at.Seed.State) });
            return Enumerable.Range(0, 10).Select(i =>
            {
                int pair = i / 2, sign = i % 2 == 0 ? -1 : 1;
                float drive = pair == 0 ? original.Bike.Drive : new[] { 0f, .25f, .60f, 1f }[pair - 1];
                var cmd = original with { Bike = new((float)Math.Clamp(original.Bike.SteeringRadians + .006 * sign, -.37, .37), drive),
                    Target = original.Target with { X = pair < 3 ? original.Target.X : .16 } };
                return new Probe235($"band-{band}-{i:00}", cmd, at, band, $"band-{band}-{pair}", sign);
            });
        }).ToArray();
        RunProbes("envelope", envelope, .50);

        void RunProbes(string stage, Probe235[] probes, double horizon)
        {
            var folder = Path.Combine(output, stage);
            var results = probes.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(probe =>
            {
                var plant = Carrier234(lab);
                var clock = End229(probe.Root.Clock, probe.Root.Seed.State.Time + horizon);
                var queue = Submit38(probe.Root.Seed, probe.Root.Queue, probe.Command);
                var world = new Propagator46(lab, plant, clock, probe.Root.Seed);
                while (!world.Done) world.Advance(queue);
                var run = world.Result(probe.Id, probe.Root.Seed, queue);
                var tape = Capture229(lab, plant, probe.Id, clock, run);
                var replay = Replay48(lab, plant, tape);
                var f = replay.Motion.Flight;
                var profile = Profile235(lab, plant, f, 1);
                var intervals = Intervals235(lab, plant, probe.Root.Seed, f);
                var result = new { probe.Id, probe.Band, probe.Pair, probe.Sign, probe.Command, probe.Root.Seed,
                    SpeedAtRoot = Speed38(probe.Root.Seed.State, plant), f.Stop, End = f.Final,
                    Activated = f.Steps.FirstOrDefault(x => x.Before.Next == queue.Length)?.Before,
                    Intervals = intervals, Exact = true, Commands = Hash46(queue.Skip(probe.Root.Queue.Length)) };
                Save(Path.Combine(folder, probe.Id + ".json.gz"), new { Result = result, Tape = tape, Profile = profile,
                    CommandOnly = true, Rejection = DescribeRejection45(plant, run.Rejected) }, true);
                return result;
            }).ToArray();
            Save(Path.Combine(folder, "results.json"), new { Stage = stage, Results = results });
            Console.WriteLine($"{stage}: {results.Length} command-only replays");
        }
    }

    private static Interval235[] Intervals235(Lab38 lab, Geometry215 g, Checkpoint38 seed, Flight38 f) =>
        Horizons235.Select(h =>
        {
            int last = Array.FindLastIndex(f.Steps, s => s.Before.Time < seed.State.Time + h - 1e-10);
            if (last < 0) return new Interval235(h, false, seed.State.Time, seed.Distance, Speed38(seed.State, g),
                0, 0, 0, 0, 0, 0, 0, 0, f.Boundary, f.Ground);
            var samples = f.Steps.Take(last + 1).Select((s, i) => Sample235(lab, g, s, f.Distances[i]))
                .Where(x => x.Time > seed.State.Time + ReactionSeconds216).ToArray();
            var end = f.Steps[last].After;
            double Mean(Func<SampleRow235, double> term) => samples.Length == 0 ? 0 :
                samples.Sum(s => term(s) * s.Dt) / samples.Sum(s => s.Dt);
            return new Interval235(h, end.Time >= seed.State.Time + h - 1e-9, end.Time, f.Distances[last],
                Speed38(end, g), Difference38(Heading38(end), Heading38(seed.State)), Mean(s => s.FrontNormal),
                Mean(s => s.FrontInwardReserve), Mean(s => s.FrontMoment.Z), Mean(s => s.FrontMoment.X),
                Mean(s => s.Curvature), samples.Length == 0 ? 0 : samples.Max(s => s.ActuatorForce.Norm),
                samples.Length == 0 ? 0 : samples.Max(s => Math.Abs(s.ActuatorPower)), f.Boundary, f.Ground);
        }).ToArray();
}
