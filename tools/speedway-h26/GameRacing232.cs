using System.Diagnostics;
using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Race232Result(GamePhysics232 Model, Plan48 Plan, double StraightDriveReleaseMeters,
        float StraightDemand, Metrics48 Metrics, Metrics48? Second, RunDigest46 Digest, bool Exact);

    private static Envelope48 Calibration232(string output, string model)
    {
        var pulses = ReadPlain214<Pulse232[]>(Path.Combine(output, "mechanics.json"))
            .Where(x => x.Model == model && x.Scenario.StartsWith("straight-", StringComparison.Ordinal) &&
                x.Input == "closed" && x.ActiveSeconds >= .15 && x.Along.HasValue).ToArray();
        return new(pulses.Select(row => new Coast48(row.StartKph - 5, row.StartKph + 5, -row.Along!.Value,
            -row.Along.Value, -row.Along.Value, 1)).ToArray(), []);
    }

    private static void Race232(Lab38 lab, string output, string[] arguments)
    {
        var stock = lab.Geometry(true);
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var historic = Original229(lab, "recovery", "recovery-21");
        var reached = Replay48(lab, stock, historic.Tape);
        var reviews = Reviews48(reached, historic.Tape.Clock).ToArray();
        var source = AtReview48(reached, historic.Tape.Clock, reviews[0]);
        var alternate = Original229(lab, "recovery", "recovery-01");
        var other = Replay48(lab, stock, alternate.Tape);
        var secondSource = AtReview48(other, alternate.Tape.Clock,
            Reviews48(other, alternate.Tape.Clock).First(i => other.Motion.Flight.Distances[i] >= alternate.Trial.Window.Exit - 20));
        var models = arguments.Length == 0 ? GamePhysics232.Main :
            arguments.Select(GamePhysics232.Find).ToArray();
        var archive = new List<Race232Result>();
        foreach (var model in models)
        {
            string directory = Path.Combine(output, "racing", model.Name);
            Directory.CreateDirectory(directory);
            var g = Plant232(lab, model);
            var envelope = Calibration232(output, model.Name);
            var rows = Enumerable.Range(0, 24).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(i =>
            {
                string id = $"{model.Name}-{i:00}";
                string path = Path.Combine(directory, id + ".json.gz");
                if (File.Exists(path)) return Read199<Race232Result>(path);
                var start = Match232(i % 4 == 3 ? secondSource : source, stock, g);
                var window = historic.Trial.Window with { Start = start.Seed.Distance };
                var second = i >= 18 ? Shift231(window, 1) : null;
                var finish = second?.Finish ?? window.Finish;
                var clock = End229(start.Clock, start.Seed.State.Time + 35);
                var plan = Candidate48(id, historic.Trial.Plan.Guide, i + 120,
                    new[] { 100d, 110, 120 }[i % 3], 83 + 7 * Radical47(i + 1, 5));
                double requestedRelease = new[] { 39d, 33, 27, 21, 17, 12 }[(i / 3) % 6];
                float demand = i % 2 == 0 ? 1 : .72f;
                bool inherited = i is 0 or 7;
                if (inherited) plan = historic.Trial.Plan with { Id = id };
                if (i is 1 or 5 or 11) plan = alternate.Trial.Plan with { Id = id, PeakDemand = plan.PeakDemand };
                var run = Run48(lab, g, basis, start with { Clock = clock }, plan, envelope, finish,
                    intervention: inherited ? null : Boost);
                var tape = Capture229(lab, g, id, clock with { FinishMeters = finish }, run);
                var replay = Replay48(lab, g, tape);
                var exact = SameMotion46(tape.Expected, Digest46(lab, g, tape.Clock, replay));
                var score = new Race232Result(model, plan, requestedRelease, demand, Observe48(g, run, window),
                    second is null ? null : Observe48(g, run, second), tape.Expected, exact);
                Save(path, score, true);
                Save(Path.Combine(directory, id + "-commands.json.gz"), new { Tape = tape, score.Exact,
                    Profile = ProfileLine47(lab, g, replay, 6), Balance = Balance46(run.Motion.Flight, g),
                    run.Decisions, Rejected = DescribeRejection45(g, run.Rejected) }, true);
                Console.WriteLine($"{id}: {score.Metrics.PeakKph:F2} km/h at peak, end {score.Metrics.End:F2} m, {score.Metrics.Stop}");
                return score;

                RollReference36 Boost(ReferenceContext44 c, RollReference36 r)
                {
                    double phase = c.Station - Half44 * Math.Floor(c.Station / Half44);
                    double toTurn = Half44 - phase;
                    if (c.Rescue > 0 || phase < lab.Bend.Length || toTurn < requestedRelease ||
                        c.FrontLoad < 150 || c.Aperture < .055 || Math.Abs(c.RollRate) > 1.15 ||
                        Math.Abs(c.Slip) > .27) return r;
                    double outward = Outward231(c.State, g, c.Body.Road.Heading);
                    double edge = Outer231(lab, g, c.State);
                    if (Math.Abs(outward) > 1.5 || edge < .85 + Math.Max(0, outward) * .32) return r;
                    double blend = Smooth37((toTurn - requestedRelease) / 5) *
                        Smooth37((plan.PeakDemand - c.Body.Speed * 3.6) / 5);
                    return r with { Drive = Math.Max(r.Drive, (float)(demand * blend)) };
                }
            }).ToArray();
            archive.AddRange(rows);
            Save(Path.Combine(output, $"racing-{model.Name}.json"), rows);
        }
        Save(Path.Combine(output, "racing.json"), archive.ToArray());
    }

    private static void Benchmark232(Lab38 lab, string output, string[] arguments)
    {
        string selected = arguments.FirstOrDefault() ?? "A";
        var baseline = GamePhysics232.Find("A");
        var candidate = GamePhysics232.Find(selected);
        var nominal = Autonomous48(lab);
        var stock = lab.Geometry(true);
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var warmup = AsTape48("benchmark warmup", nominal);
        double end = warmup.Seed.State.Time + .25;
        var ready = new ReferenceTape46("benchmark warmup", warmup.Seed, warmup.Tape, end, null, "nominal");
        _ = ReplayCanonical46(lab, stock, ready, End229(warmup.Clock, end));
        var results = new[] { baseline, baseline with { Name = "A-race", DeferredAuthority = true } }
            .Concat(selected == "A" ? [] : new[] { candidate, candidate with { Name = selected + "-race", DeferredAuthority = true } })
            .Select(model => Execute(model)).ToArray();
        Save(Path.Combine(output, "runtime.json"), new
        {
            Host = Environment.MachineName, Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            OS = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            Processors = Environment.ProcessorCount, Workers = 1, PhysicalReactionSeconds = ReactionSeconds216,
            Results = results
        });

        object Execute(GamePhysics232 model)
        {
            var g = Plant232(lab, model);
            var at = new Start47(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
            var benchmarkStart = Match232(at, stock, g);
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long wall = Stopwatch.GetTimestamp();
            var run = RunLine47(lab, g, basis, benchmarkStart, nominal.Proposal, Four45);
            double elapsed = Stopwatch.GetElapsedTime(wall).TotalSeconds;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var digest = Digest46(lab, g, nominal.Clock, run);
            var source = new ReferenceTape46(model.Name, benchmarkStart.Seed, run.Motion.Tape,
                nominal.Clock.RawEnd!.Value, Four45, "benchmark command-only replay");
            var counts = new GameCost232();
            CanonicalRun46 measured;
            try
            {
                GameCost232.Current = counts;
                measured = ReplayCanonical46(lab, g, source, nominal.Clock, controllerStop: ControllerStop46(run));
            }
            finally { GameCost232.Current = null; }
            var f = run.Motion.Flight;
            double seconds = f.Final.State.Time - benchmarkStart.Seed.State.Time;
            bool exact = SameMotion46(digest, Digest46(lab, g, nominal.Clock, measured));
            Console.WriteLine($"{model.Name}: {seconds:F2} simulated s, wall {elapsed:F2} s, exact {exact}, {f.Stop}");
            return new
            {
                Model = model, PlantCPU = run.IntegrationCpu, ControllerCPU = run.ControllerCpu, WallSeconds = elapsed,
                AllocatedBytes = allocated, Timing = Timing44(run.Decisions), SimulatedSeconds = seconds,
                CpuPerSimulatedSecond = (run.IntegrationCpu + run.ControllerCpu) / seconds,
                Exact = exact, StockMotion = SameMotion46(digest, nominal.Live), Four = f.Final.Distance >= Four45, Digest = digest,
                Profile = counts.Receipt()
            };
        }
    }

    private static void Held232(Lab38 lab, string output, string[] arguments)
    {
        string selected = arguments.FirstOrDefault() ?? "A";
        var model = GamePhysics232.Find(selected) with { Name = selected + "-race", DeferredAuthority = true };
        var g = Plant232(lab, model);
        var nominal = Autonomous48(lab);
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var starts = new[] { new Held48("game-held-A", -.09, -.038), new("game-held-B", .21, .051),
            new Held48("game-held-C", -.18, .062), new("game-held-D", .12, -.065) };
        Save(Path.Combine(output, "held-freeze.json"), new { Model = model, nominal.Proposal, Starts = starts,
            Selection = "Held physics-tier check under the frozen rolling baseline controller." });
        var results = starts.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(h =>
        {
            var equilibrium = SteadyCircle215(lab.Engine(g), g, lab.Fixture.Rest(g, NominalSupport216),
                (40 + h.DeltaKph) / 3.6, 0, nominal.Seed.State.Time, lab.Fixture.Ratio, balanceRider: true);
            if (equilibrium.Residual > .005) throw new InvalidOperationException("Fresh start equilibrium failed.");
            var root = new Checkpoint38(Place36(equilibrium.State, lab.Bend.Entry + nominal.Seed.Distance, 8.2 + h.Offset),
                nominal.Seed.Distance);
            var at = new Start47(root, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
            return AutonomousCase48(lab, g, basis, new([], []), at, null, nominal.Proposal, h.Name, output);
        }).ToArray();
        Save(Path.Combine(output, "held-results.json"), new { Model = model, Starts = starts, Results = results });
    }

    private static void Multi232(Lab38 lab, string output)
    {
        var g = Plant232(lab, GamePhysics232.Find("A") with { Name = "A-race", DeferredAuthority = true });
        var trace = AsTape48("independent riders", Autonomous48(lab));
        double end = trace.Seed.State.Time + 2;
        var clock = End229(trace.Clock, end);
        _ = ReplayCanonical46(lab, g, new(trace.Name, trace.Seed, trace.Tape, end, null, "warmup"), clock);
        var rows = new[] { 1, 4, 4, 1 }.Select(workers =>
        {
            var plants = Enumerable.Range(0, workers).Select(_ => new Propagator46(lab, g, clock, trace.Seed)).ToArray();
            long began = Stopwatch.GetTimestamp(), cpu = ThreadTicks43();
            while (plants.Any(p => !p.Done))
                foreach (var plant in plants) plant.Advance(trace.Tape);
            double elapsed = Stopwatch.GetElapsedTime(began).TotalSeconds;
            return new
            {
                Motorcycles = workers, WallSeconds = elapsed, CpuSeconds = (ThreadTicks43() - cpu) / 1e7,
                Accepted = plants.Select(p => p.Rows.Count).ToArray(),
                Same = plants.All(p => p.State == plants[0].State), SimulatedSecondsPerMotorcycle = 2
            };
        }).ToArray();
        Save(Path.Combine(output, "independent-motorcycles.json"), new
        {
            SharedWorld = false, MutualContact = false, Controller = false,
            Note = "Interleaved independent plants on one worker. Includes their own strict swept checks.", Results = rows
        });
    }

    private static void HeldReplay232(Lab38 lab, string output, string[] paths)
    {
        if (paths.Length == 0) throw new ArgumentException("At least one frozen holdout directory is required.");
        var jobs = paths.SelectMany(path =>
        {
            var recording = ReadPlain214<JsonElement>(Path.Combine(path, "held-results.json"));
            var model = recording.GetProperty("Model").Deserialize<GamePhysics232>(Json)
                ?? throw new InvalidOperationException("The holdout does not declare its physics.");
            return recording.GetProperty("Results").EnumerateArray().Select(row =>
                (Model: model, Path: Path.Combine(path, row.GetProperty("Name").GetString() + ".json.gz"))).ToArray();
        }).ToArray();
        var results = jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var geometry = Plant232(lab, job.Model);
            var archive = Read199<JsonElement>(job.Path);
            var tape = archive.GetProperty("Tape").Deserialize<Tape48>(Json)
                ?? throw new InvalidOperationException("The holdout has no command tape.");
            var replay = Replay48(lab, geometry, tape);
            var actual = Digest46(lab, geometry, tape.Clock, replay);
            return new { job.Model.Name, Case = tape.Name, CommandOnly = true, Expected = tape.Expected, Actual = actual };
        }).ToArray();
        Save(Path.Combine(output, "held-command-only.json"), results);
    }
}
