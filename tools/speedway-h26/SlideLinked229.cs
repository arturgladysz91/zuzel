namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Relay229(string Id, double ReleaseMeters, float Drive, int Recipe);

    private static void Linked229(Lab38 lab, Geometry215 g, string output, string[] arguments)
    {
        bool extension = arguments.Contains("extension");
        bool followup = arguments.Contains("followup");
        bool limit = arguments.Contains("limit");
        if (followup && !extension) throw new ArgumentException("The second-straight follow-up requires extension.");
        if (limit && !followup) throw new ArgumentException("The limit screen requires the Recovery-21 follow-up.");
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var envelope = ReadPlain214<Envelope48>(Source46(lab, 228, "force-envelope.json"));
        var originals = Recovery229.Select(id => Original229(lab, "recovery", id)).ToArray();
        var cohort = followup ? originals.Skip(1).Take(1) : extension ? originals.Take(2) : originals.Take(1);
        var roots = cohort.Select(o =>
        {
            var replay = Replay48(lab, g, o.Tape, schedule: true);
            var window = o.Trial.Window;
            var f = replay.Motion.Flight;
            double exit = extension ? window.NextExit : window.Exit;
            int cut = Reviews48(replay, o.Tape.Clock).Last(i => f.Distances[i] <= exit);
            // The zero-override control continues the exact accepted motion through the original 22 m endpoint.
            var terminal = f.Final;
            double nextReview = Review47(o.Tape.Clock.Review!.Anchor!.Value, terminal.State.Time + 1e-8);
            var extensionClock = End229(o.Tape.Clock, nextReview);
            var extended = extension ? Replay48(lab, g,
                o.Tape with { Clock = extensionClock }, enforce: false) : replay;
            if (extension && (extended.Motion.Flight.Steps.Length < f.Steps.Length ||
                !extended.Motion.Flight.Steps.Take(f.Steps.Length).Select(s => s.After).SequenceEqual(f.Steps.Select(s => s.After))))
                throw new InvalidOperationException("Extending to the next review changed an accepted historical step.");
            var start = AtReview48(replay, o.Tape.Clock, cut);
            var exactStart = extension ? AtReview48(extended, extensionClock, extended.Motion.Flight.Steps.Length - 1) : start;
            var end = extension ? window.Finish + Half44 : window.Finish;
            var clock = End229(start.Clock, start.Seed.State.Time + 16, end);
            return (Original: o, Replay: replay, Cut: cut, Start: start with { Clock = clock }, Window: window, Exit: exit, End: end,
                Extended: extended, ExactStart: exactStart with { Clock = clock });
        }).ToArray();
        var releasePoints = limit ? new[] { 15d, 16, 17, 18, 19 } : followup ? [16d, 18, 20, 22, 24, 26] :
            extension ? [0d, 15, 25, 35, 45, 50] : [20d, 30, 40, 50];
        var driveLevels = limit ? new[] { .785f, .795f, .805f, .815f, .825f, .835f, .845f, .855f, .865f, .875f } :
            followup ? [.58f, .64f, .71f, .78f, .85f] : [.45f, .72f, 1f];
        int[] recipes = limit ? [1] : followup ? [1, 5] : extension ? [0, 1] : [0, 1, 2, 3, 4];
        var trials = from root in roots from release in releasePoints from power in driveLevels
            from recipe in recipes
            where release > 0 || power == driveLevels[0]
            let id = FormattableString.Invariant($"{root.Original.Tape.Name}-{release:00}-{power * 100:00}-{recipe}")
            select (root, new Relay229(limit ? FormattableString.Invariant($"limit-{release:00}-{power * 1000:000}") : id,
                release, power, recipe));
        var results = trials.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var (root, plan) = job;
            var (original, replay, cut, start, w, exit, end, extended, exactStart) = root;
            if (extension && plan.ReleaseMeters == 0)
            {
                replay = extended;
                start = exactStart;
                cut = extended.Motion.Flight.Steps.Length - 1;
            }
            var exitPlan = originals[plan.Recipe % originals.Length].Trial.Plan;
            Plan48 turn = plan.Recipe switch
            {
                0 => Original229(lab, "turn-in", "turn-120-08").Trial.Plan,
                1 or 5 => original.Trial.Plan,
                2 => exitPlan with { Mode = Guidance48.Force },
                3 => exitPlan with { Mode = Guidance48.EarlySlide },
                _ => exitPlan with { Mode = Guidance48.Legacy }
            };
            var suffix = Run48(lab, g, basis, start, turn with { Id = plan.Id }, envelope, end, periodic: Select,
                intervention: Accelerate);
            var minima = PrefixMinima48(lab, g, replay.Motion.Flight, 0)[cut];
            var combined = Join48(replay, suffix, original.Tape.Seed, 0, cut + 1,
                (Math.Min(minima.Boundary, H36Footprint.Clearance(lab.Track, g, original.Tape.Seed.State, true)),
                 Math.Min(minima.Ground, H36Footprint.GroundMargin(g, original.Tape.Seed.State))));
            var first = Observe48(g, combined, w);
            var secondWindow = new Window48(w.Start, w.NextExit, w.Entry + Half44, w.Apex + Half44,
                w.NextExit + Half44, w.Finish + Half44);
            var second = extension ? Observe48(g, combined, secondWindow) : null;
            var flight = suffix.Motion.Flight;
            var result = new { Plan = plan, Source = original.Tape.Name, Root = original.Tape.Seed, Fork = start.Seed,
                First = first, Second = second, ForecastRefusal = ControllerStop46(suffix).HasValue,
                Rejected = DescribeRejection45(g, suffix.Rejected), suffix.ControllerCpu, suffix.IntegrationCpu,
                Boundary = flight.Boundary, Ground = flight.Ground, flight.Stop };
            Save(Path.Combine(output, plan.Id + ".json.gz"), new { Result = result,
                Tape = Capture229(lab, g, plan.Id, start.Clock, combined), Profile = ProfileLine47(lab, g, combined, 12) }, true);
            Console.WriteLine($"{plan.Id}: {flight.Final.Distance:F2} m {flight.Stop}");
            return result;

            Plan48 Select(Checkpoint38 at, Forces215? forces)
            {
                double entry = extension ? w.Entry + Half44 : w.Entry;
                if (at.Distance <= entry + 29 || forces is null) return turn;
                double rate = Math.Abs(RollRate36(at.State, g.Motion(at.State).BodyRate));
                if (rate > .85 || forces.Front.Normal < 360 || Math.Abs(forces.RearSlip) > .27) return turn;
                return exitPlan;
            }

            RollReference36 Accelerate(ReferenceContext44 c, RollReference36 reference)
            {
                double offset = c.Station - exit;
                if (plan.Recipe == 5 && offset >= plan.ReleaseMeters && offset < plan.ReleaseMeters + 10 &&
                    c.Aperture < .105 && Math.Abs(c.RollRate) > .30)
                    return reference with { Roll = Math.Clamp(reference.Roll - .075 * c.RollRate, c.Floor, .43) };
                if (offset >= plan.ReleaseMeters || plan.ReleaseMeters <= 0) return reference;
                float drive = Math.Max(reference.Drive, plan.Drive);
                if (plan.Recipe >= 2 && (c.FrontLoad < 150 || (Math.Abs(c.RollRate) > 1.40 && c.Aperture < .06)))
                    return reference;
                return reference with { Drive = drive };
            }
        }).ToArray();
        Save(Path.Combine(output, "linked.json"), results);
    }
}
