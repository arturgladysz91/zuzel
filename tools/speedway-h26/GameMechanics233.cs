namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Sustain233(Lab38 lab, string output)
    {
        var stock = lab.Geometry(true);
        var basis = Basis233(lab);
        var guide = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var envelope = Envelope233(lab);
        var scenarios = Read199<Scenario232[]>(Source46(lab, 232, "seeds.json.gz")).Where(s => s.Id != "straight-80");
        var inputs = new[] { new Input232("closed", 0, 0), new("progressive", 0, -.085),
            new("part", .35f, 0), new("high", .75f, 0), new("full", 1, 0) };
        var cases = (from soil in new[] { 0d, .06, .12, .18 } from scenario in scenarios from input in inputs
                     select (soil, scenario, input)).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            double soil = job.soil;
            var g = Plant233(lab, RaceModel233("B") with { SoilResistance = soil }, Exact233);
            var at = Match232(job.scenario.Start, stock, g);
            string id = $"{Math.Round(100 * soil):00}-{job.scenario.Id}-{job.input.Id}";
            var (initial, _) = Command232(at, id, job.input);
            var finish = at.Seed.State.Time + 2.05;
            var clock = End229(at.Clock, finish);
            var trace = initial with { Until = finish };
            var open = ReplayCanonical46(lab, g, trace, clock);
            var cases = new List<(string Mode, CanonicalRun46 Run)> { ("held command", open) };
            // A selected subset preserves live steering and posture. Drive is the
            // controlled intervention, with the original delay and budgets.
            if (job.scenario.Id is "straight-100" or "straight-120" or "initiation" or "slide" or "exit" &&
                (soil is 0 or .12) && job.input.Id != "progressive")
            {
                var live = Run48(lab, g, basis, at with { Clock = clock }, guide, envelope, 100000,
                    intervention: (context, proposal) => proposal with { Drive = job.input.Drive });
                cases.Add(("live steering", live));
            }
            return cases.Select(pair =>
            {
                var (mode, run) = pair;
                var flight = run.Motion.Flight;
                double activation = at.Seed.State.Time + .05;
                var after = flight.Steps.Where(r => r.Before.Time >= activation - 1e-9).ToArray();
                var windows = new[] { .6, 1, 1.5, 2 }.Select(target =>
                {
                    var used = after.TakeWhile(r => r.After.Time <= activation + target + 1e-9).ToArray();
                    var end = used.LastOrDefault()?.After;
                    var ledger = Ledger229(g, used, lab.Fixture.Ratio, SharedWorldSpeedway.Engine500Parameters.Default.Efficiency);
                    ledger = ledger with { RearLongitudinalJ = ledger.RearLongitudinalJ -
                        used.Sum(r => r.Forces.SoilResistanceNewtons * RearSlip229(g, r) * r.Plan.Duration) };
                    return new
                    {
                        TargetSeconds = target, Complete = end is { } tail && tail.Time >= activation + target - .002501,
                        Work = ledger, SoilJ = used.Sum(r => r.Forces.SoilLossWatts * r.Plan.Duration),
                        InitialKph = used.Length == 0 ? (double?)null : Speed38(used[0].Before, g),
                        EndKph = end is { } s ? Speed38(s, g) : (double?)null,
                        HeadingChange = end is { } v ? Difference38(Heading38(v), Heading38(used[0].Before)) : (double?)null,
                        MinFront = used.Length == 0 ? (double?)null : used.Min(r => r.Forces.Front.Normal),
                        MaxRear = used.Length == 0 ? (double?)null : used.Max(r => r.Forces.Rear.Normal),
                        MeanRearSlip = ledger.Seconds <= 0 ? (double?)null :
                            used.Sum(r => r.Forces.RearSlip * r.Plan.Duration) / ledger.Seconds
                    };
                }).ToArray();
                var tape = Capture229(lab, g, id, clock with
                { FinishMeters = mode == "live steering" ? 100000 : null }, run);
                Save(Path.Combine(output, id + (mode == "held command" ? "-held" : "-live") + ".json.gz"),
                    new { Id = id, Mode = mode, Soil = soil, Tape = tape, Windows = windows,
                        Profile = ProfileLine47(lab, g, run, 8), run.Decisions,
                        Rejected = DescribeRejection45(g, run.Rejected) }, true);
                return new { Id = id, Mode = mode, Soil = soil, Scenario = job.scenario.Id, Input = job.input.Id,
                    ReachedKph = Speed38(at.Seed.State, g), Windows = windows, flight.Stop, flight.Final,
                    flight.Boundary, flight.Ground };
            }).ToArray();
        }).SelectMany(x => x).ToArray();
        Save(Path.Combine(output, "sustained.json"), cases);
    }

    private static void Mesh233(Lab38 lab, string output)
    {
        var archive = Archive232(lab, 232, "speed/B/B-100-0-commands.json.gz");
        var stock = Plant232(lab, GamePhysics232.Find("B"));
        var original = Replay48(lab, stock, archive);
        var f = original.Motion.Flight;
        var reviews = Reviews48(original, archive.Clock).ToArray();
        var checkpoints = new[] { 423d, 459, 487, 524, 565 }.Select(station =>
            AtReview48(original, archive.Clock, reviews.MinBy(i => Math.Abs(f.Distances[i] - station)))).ToArray();
        var groups = checkpoints.Select((at, index) =>
        {
            double end = at.Seed.State.Time + 1.5;
            var packet = new ReferenceTape46("mesh-" + index, at.Seed, archive.Tape, end, null, archive.Name);
            var clock = End229(at.Clock, end);
            var benchmark = ReplayCanonical46(lab, stock, packet, clock);
            var modes = new[] { ("B2.5", Exact233), ("B5", Exact233 with { NominalStepSeconds = .005 }),
                ("B10", Exact233 with { NominalStepSeconds = .010 }), ("B20", Exact233 with { NominalStepSeconds = .020 }),
                ("compact", Exact233 with { CompactDrive = true }), ("quadratic-pads", Exact233 with { QuadraticPads = true }) };
            return modes.Select(recipe =>
            {
                var (name, settings) = recipe;
                var g = Plant233(lab, RaceModel233("B"), settings);
                var timing = clock with { StepTicks = Clock46.Tick(settings.NominalStepSeconds) };
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                var trial = ReplayCanonical46(lab, g, packet, timing);
                double seconds = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds;
                var b = benchmark.Motion.Flight;
                var c = trial.Motion.Flight;
                var compare = c.Steps.Where((step, i) => i % 8 == 0 && step.After.Time <= b.Final.State.Time).Select(row =>
                {
                    var r = b.Steps.MinBy(x => Math.Abs(x.After.Time - row.After.Time))!;
                    var delta = row.After.Time - r.After.Time;
                    var predicted = r.After.Center + r.After.Momentum * (delta / g.Base.Mass);
                    return new { Xy = (row.After.Center - predicted).Plane.Norm,
                        Kph = Math.Abs(Speed38(row.After, g) - Speed38(r.After, stock)),
                        Roll = Math.Abs(row.After.Pose.Roll - r.After.Pose.Roll),
                        Yaw = Math.Abs(Difference38(row.After.Pose.Yaw, r.After.Pose.Yaw)),
                        FrontN = Math.Abs(row.Forces.Front.Normal - r.Forces.Front.Normal),
                        RearN = Math.Abs(row.Forces.Rear.Normal - r.Forces.Rear.Normal) };
                }).ToArray();
                return new { name, settings, at.Seed.Distance, Wall = seconds,
                    trial.IntegrationCpu, Complete = c.Final.State.Time >= end - 1e-9, c.Stop, c.Boundary, c.Ground,
                    Error = compare, Balance = Balance46(c, g), Digest = Digest46(lab, g, timing, trial),
                    StockExact = SameMotion46(Digest46(lab, stock, clock, benchmark), Digest46(lab, g, timing, trial)),
                    MaxStep = c.Steps.Select(r => r.Plan.Duration).DefaultIfEmpty().Max(), Final = c.Final,
                    ReferenceFinal = b.Final, tape = Capture229(lab, g, name, timing, trial) };
            }).ToArray();
        }).ToArray();
        Save(Path.Combine(output, "mesh.json.gz"), groups, true);
        var launches = new[] { ("B", Exact233), ("compact", Exact233 with { CompactDrive = true }) }.Select(recipe =>
        {
            var g = Plant233(lab, RaceModel233("B"), recipe.Item2);
            var shaft = lab.Engine(g);
            var initial = lab.Fixture.Rest(g, NominalSupport216) with
            { Time = lab.Fixture.Release, Crank = 4000 * Math.PI / 30 * g.Base.CrankInertia };
            var start = initial;
            var command = new Command215(new(0, 1), default);
            Activation215[] tape = [new(initial.Time, initial.Time + .05, command)];
            var rows = new List<Step215>();
            string stop = "rig horizon";
            while (start.Time < initial.Time + 1.2 - 1e-10)
            {
                try
                {
                    var row = shaft.Step(start, tape, Math.Min(.0025, initial.Time + 1.2 - start.Time));
                    rows.Add(row);
                    start = row.After;
                }
                catch (InvalidOperationException failure) { stop = failure.Message; break; }
            }
            return new { Name = recipe.Item1, Initial = initial, Tape = tape, Terminal = start, Stop = stop,
                Kph = Speed38(start, g), Rows = rows.Select(r => new
                {
                    r.After, r.Forces.EngineRpm, r.Forces.RearSlip, r.Forces.TransmissionLoss, r.EnergyResidual,
                    Front = r.Forces.Front.Normal, Rear = r.Forces.Rear.Normal
                }) };
        }).ToArray();
        Save(Path.Combine(output, "launch-rig.json.gz"), launches, true);
    }
}
