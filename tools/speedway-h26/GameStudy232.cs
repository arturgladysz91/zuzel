using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private const string Base232 = "9135b81e2ae0a70a00ae29aaffdce8a67e469596";
    private sealed record Scenario232(string Id, Start47 Start, string Source);
    private sealed record Input232(string Id, float Drive, double AngleDelta);
    private sealed record Pulse232(string Model, string Scenario, string Input, double StartKph, double Drive,
        double ActiveSeconds, double? Along, double? Inward, double MinimumFront, double MeanRear, double RearImpulse,
        double PositiveRearSeconds, double PoweredDecelerationSeconds, double PoweredSlideDecelerationSeconds,
        double EngineJ, double EngineLossJ, double SoilLossJ, double ShearLossJ, double TranslationalKineticChangeJ,
        double CrankChangeJ, double WheelChangeJ, double ResidualJ, double MaxForceUtilization,
        double MaxAbsRoll, double MaxAbsYawRate, double MaxAbsRearSlip, double Boundary, double Ground, string Stop);

    private static void GameStudy232(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "mechanics": Mechanics232(lab, output); break;
            case "references": References232(lab, output); break;
            case "race": Race232(lab, output, arguments.Skip(1).ToArray()); break;
            case "speed": Speed232(lab, output); break;
            case "benchmark": Benchmark232(lab, output, arguments.Skip(1).ToArray()); break;
            case "held": Held232(lab, output, arguments.Skip(1).ToArray()); break;
            case "held-replay": HeldReplay232(lab, output, arguments.Skip(1).ToArray()); break;
            case "multi": Multi232(lab, output); break;
            default: throw new ArgumentException("Use references, mechanics, race, speed, benchmark, held, held-replay or multi.");
        }
    }

    private static Geometry215 Plant232(Lab38 lab, GamePhysics232 model)
    {
        var basis = lab.Fixture.Base;
        if (model == GamePhysics232.Find("A")) return lab.Geometry(true);
        return new(basis with { CrankInertia = model.CrankInertia, WheelInertia = model.RearInertia },
            Axes215.All, new Leg216(), H36Footprint, gamePhysics: model);
    }

    // At a matched intervention, re-encode the same generalized velocities once
    // in the variant's momentum coordinates. Integration never remaps them.
    private static Start47 Match232(Start47 start, Geometry215 stock, Geometry215 candidate)
    {
        if (stock.Base.CrankInertia == candidate.Base.CrankInertia && stock.Base.WheelInertia == candidate.Base.WheelInertia)
            return start;
        var s = start.Seed.State;
        var m = stock.Motion(s);
        var reencoded = s with
        {
            Crank = s.Crank / stock.Base.CrankInertia * candidate.Base.CrankInertia,
            Wheel = s.Wheel / stock.Base.WheelInertia * candidate.Base.WheelInertia
        };
        reencoded = candidate.WithRates(reencoded, m.BodyRate, m.RiderRate, m.LegRate);
        var v = candidate.Motion(reencoded);
        if ((v.BodyRate - m.BodyRate).Norm > 1e-10 || (v.RiderRate - m.RiderRate).Norm > 1e-10 ||
            Math.Abs(v.LegRate - m.LegRate) > 1e-10)
            throw new InvalidOperationException("Matched variant changes the starting generalized velocities.");
        return start with { Seed = start.Seed with { State = reencoded } };
    }

    private static Tape48 Archive232(Lab38 lab, int study, string path)
    {
        var archive = Read199<JsonElement>(Source46(lab, study, path));
        return (archive.GetProperty("Tape").Deserialize<Tape48>(Json)
            ?? throw new InvalidOperationException("Missing archive tape."));
    }

    private static void References232(Lab38 lab, string output)
    {
        var g = lab.Geometry(true);
        var reference = Original229(lab, "recovery", "recovery-21").Tape;
        var cases = new[] { reference, Archive232(lab, 229, "limit/limit-17-855.json.gz"),
            Archive232(lab, 229, "limit/limit-17-875.json.gz"),
            AsTape48("autonomous-refine-10", Autonomous48(lab)),
            Archive232(lab, 231, "corridor/corridor-20-100-3.json.gz"),
            Archive232(lab, 231, "plateau/plateau--07-100-3.json.gz") };
        double cutStation = 428.046;
        var results = cases.AsParallel().AsOrdered().WithDegreeOfParallelism(3).Select(tape =>
        {
            var replay = Replay48(lab, g, tape);
            var f = replay.Motion.Flight;
            object? release = null;
            if (tape == reference)
            {
                var releases = tape.Tape.Where(q => q.Command.Bike.Drive == 0 &&
                    q.Requested > tape.Seed.State.Time).Select(q =>
                {
                    int i = Enumerable.Range(0, f.Steps.Length).MinBy(j => Math.Abs(f.Steps[j].After.Time - q.Requested));
                    return new { q.Requested, q.Time, Station = f.Distances[i], Kph = Speed38(f.Steps[i].After, g), Index = i };
                });
                release = releases.MinBy(q => Math.Abs(q.Station - cutStation));
            }
            return new { tape.Name, CommandOnly = true, Expected = tape.Expected, Actual = Digest46(lab, g, tape.Clock, replay),
                Release = release, LiveStop = tape.Expected.Stop, ReplayedStop = f.Stop };
        }).ToArray();
        Save(Path.Combine(output, "references.json"), new { Base = Base232, NativeWorlds = 0, Results = results });
    }

    private static Scenario232[] Reached232(Lab38 lab, Geometry215 g)
    {
        var fast = AsTape48("fast-straight", FastExit48(lab).Diagnostic);
        var c = AsTape48("onset-40", Onset48(lab, 40));
        var recovery = Original229(lab, "recovery", "recovery-21");
        var fastFlight = Replay48(lab, g, fast);
        var cFlight = Replay48(lab, g, c);
        var recoveryFlight = Replay48(lab, g, recovery.Tape);
        var h = recovery.Trial.Window;
        return new[] { 80, 90, 100, 110, 120, 130 }.Select(target =>
        {
            var tape = target == 80 ? c : fast;
            var run = target == 80 ? cFlight : fastFlight;
            var f = run.Motion.Flight;
            var index = Reviews48(run, tape.Clock).Where(i => f.Distances[i] >= h.Exit && f.Distances[i] <= h.Entry)
                .MinBy(i => Math.Abs(Speed38(f.Steps[i].After, g) - target));
            return new Scenario232($"straight-{target}", AtReview48(run, tape.Clock, index), tape.Name);
        }).Concat(new[] { ("initiation", h.Entry + 7), ("slide", h.Entry + 29), ("mid-slide", h.Entry + 60),
            ("late-slide", h.NextExit - 12), ("exit", h.NextExit - 3) }.Select(point =>
        {
            var i = Reviews48(recoveryFlight, recovery.Tape.Clock)
                .MinBy(i => Math.Abs(recoveryFlight.Motion.Flight.Distances[i] - point.Item2));
            return new Scenario232(point.Item1, AtReview48(recoveryFlight, recovery.Tape.Clock, i), recovery.Tape.Name);
        })).ToArray();
    }

    private static (ReferenceTape46 Input, ClockPlan46 Clock) Command232(Start47 at, string id, Input232 input,
        long stepTicks = Clock46.StockTicks)
    {
        double issue = at.Seed.State.Time;
        var previous = at.Queue.Length == 0 ? at.Seed.State.Command : at.Queue[^1].Command;
        double[] fractions = input.AngleDelta == 0 ? [0] : [.35, .70, 1];
        var tape = at.Queue.Concat(fractions.Select((fraction, i) =>
        {
            double requested = issue + i * Cadence38;
            var command = previous with { Bike = new((float)Steering39(previous.Bike.SteeringRadians +
                input.AngleDelta * fraction), input.Drive) };
            return new Activation215(requested, requested + ReactionSeconds216, command);
        })).ToArray();
        double end = issue + .35;
        var clock = End229(at.Clock, end) with { StepTicks = stepTicks };
        return (new(id, at.Seed, tape, end, null, "Study #232 reached-state intervention"), clock);
    }

    private static void Mechanics232(Lab38 lab, string output)
    {
        var g = lab.Geometry(true);
        var states = Reached232(lab, g);
        var inputs = new[] { new Input232("closed", 0, 0), new("part", .35f, 0), new("high", .75f, 0),
            new("full", 1, 0), new("progressive-closed", 0, -.085), new("progressive-part", .35f, -.085),
            new("progressive-full", 1, -.085), new("countersteer-high", .75f, .085) };
        var variants = GamePhysics232.Main;
        Save(Path.Combine(output, "protocol.json"), new { Base = Base232, Geometry = lab.Fixture.Base, lab.Fixture.Ratio,
            Engine = Engine500Parameters.Default, Engine500.Curve, Launch = LaunchParameters144.Default,
            RearWheel = Physics.RearWheel ?? RearWheelParameters.Default, StockLoss = Settings202("H28-F").H26!.EngineLoss,
            Models = variants, Inputs = inputs, PhysicalReactionSeconds = ReactionSeconds216, NativeWorlds = 0 });
        Save(Path.Combine(output, "seeds.json.gz"), states, true);

        var series = from model in variants from state in states from input in inputs select (model, state, input);
        var matrix = series.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var (model, state, input) = job;
            return Measure232(lab, g, model, state, input, output);
        }).ToArray();
        Save(Path.Combine(output, "mechanics.json"), matrix);

        var adjustments = new[]
        {
            variants[1] with { Name = "B-low", CrankInertia = .006, RearInertia = .55, Pumping = .005 },
            variants[1] with { Name = "B-high", CrankInertia = .014, RearInertia = 1.05, Pumping = .012 },
            variants[1] with { Name = "B-inertia-only", Pumping = .005 },
            variants[1] with { Name = "B-pumping-only", CrankInertia = .010, RearInertia = .90 },
            variants[2] with { Name = "C-low", SoilResistance = .06 },
            variants[2] with { Name = "C-high", SoilResistance = .18 }
        };
        var sensitivity = (from model in adjustments from state in states.Where(s =>
                s.Id is "straight-100" or "straight-120" or "slide" or "exit")
            from input in inputs.Where(p => p.Id is "closed" or "progressive-part" or "full")
            select (model, state, input)).AsParallel().AsOrdered().WithDegreeOfParallelism(6)
            .Select(job => Measure232(lab, g, job.model, job.state, job.input, output)).ToArray();
        Save(Path.Combine(output, "sensitivity.json"), sensitivity);

        var convergence = (from model in variants from state in states.Where(s => s.Id is "straight-110" or "slide")
            from input in inputs.Where(p => p.Id is "closed" or "full") from divisor in new[] { 2, 4 }
            select (model, state, input, divisor)).AsParallel().AsOrdered().WithDegreeOfParallelism(6)
            .Select(job => Measure232(lab, g, job.model, job.state, job.input, output, job.divisor)).ToArray();
        Save(Path.Combine(output, "convergence.json"), convergence);
    }

    private static Pulse232 Measure232(Lab38 lab, Geometry215 stock, GamePhysics232 model, Scenario232 source,
        Input232 input, string output, int divisor = 1)
    {
        var g = Plant232(lab, model);
        var start = Match232(source.Start, stock, g);
        string id = $"{model.Name}-{source.Id}-{input.Id}" + (divisor == 1 ? "" : $"-dt{divisor}");
        var (trace, clock) = Command232(start, id, input, Clock46.StockTicks / divisor);
        var run = ReplayCanonical46(lab, g, trace, clock);
        var f = run.Motion.Flight;
        var r = f.Steps.Where(x => x.Before.Time >= start.Seed.State.Time + ReactionSeconds216 - 1e-10).ToArray();
        var ledger = Ledger229(g, r, lab.Fixture.Ratio, Engine500Parameters.Default.Efficiency);
        double Sum(Func<Step215, double> rate) => r.Sum(s => s.Plan.Duration * rate(s));
        double Max(Func<Step215, double> value) => r.Length == 0 ? 0 : r.Max(value);
        double Along(Step215 row) => (Speed38(row.After, g) - Speed38(row.Before, g)) / (3.6 * row.Plan.Duration);
        bool PoweredDeceleration(Step215 row) => row.Forces.EnginePower > 100 && Along(row) < 0;
        double soil = Sum(x => x.Forces.SoilLossWatts);
        double shear = ledger.FrontSlipJ + ledger.RearLateralJ + ledger.RearLongitudinalJ -
            Sum(x => x.Forces.SoilResistanceNewtons * RearSlip229(g, x));
        var result = new Pulse232(model.Name, source.Id, input.Id, Speed38(start.Seed.State, g), input.Drive,
            ledger.Seconds, ledger.Along, ledger.Inward, r.Length == 0 ? 0 : r.Min(x => x.Forces.Front.Normal),
            ledger.Seconds == 0 ? 0 : Sum(x => x.Forces.Rear.Normal) / ledger.Seconds,
            Sum(x => x.Forces.Rear.Longitudinal), Sum(x => x.Forces.Rear.Longitudinal > 0 ? 1 : 0),
            Sum(x => PoweredDeceleration(x) ? 1 : 0),
            Sum(x => PoweredDeceleration(x) && Inward229(g, x) > 1 &&
                Math.Abs(x.Forces.Rear.Patch.Velocity.Dot(x.Forces.Rear.Patch.Side)) > 1 ? 1 : 0),
            ledger.EngineJ, ledger.EngineDragJ, soil, shear, ledger.TranslationChangeJ,
            ledger.CrankChangeJ, ledger.WheelChangeJ, ledger.ResidualJ, Max(x => x.Forces.Rear.Utilization),
            Max(x => Math.Abs(x.After.Pose.Roll)), Max(x => Math.Abs(g.Motion(x.After).WorldRate.Z)),
            Max(x => Math.Abs(x.Forces.RearSlip)), f.Boundary, f.Ground, f.Stop);
        if (r.Any(x => x.Forces.SoilLossWatts < 0 || x.Forces.Rear.Utilization > 1 + 1e-8 ||
            x.Forces.Front.Normal < 0 || x.Forces.Rear.Normal < 0))
            throw new InvalidOperationException("Passive contact force or budget violation.");
        string directory = Path.Combine(output, "pulses");
        Directory.CreateDirectory(directory);
        Save(Path.Combine(directory, id + ".json.gz"), new { Result = result, Model = model, Source = source.Source,
            Archive = Capture229(lab, g, id, clock, run), LedgerStockFields = ledger, SoilCorrectedShearJ = shear,
            Samples = Samples229(g, r, lab.Fixture.Ratio, Engine500Parameters.Default.Efficiency),
            Accepted = f.Steps.Select((s, i) => new { Station = f.Distances[i], s.After, s.Forces.SoilLossWatts,
                s.Forces.SoilResistanceNewtons, Along = Along(s), Inward = Inward229(g, s), s.EnergyResidual }),
            Rejected = DescribeRejection45(g, run.Rejected) }, true);
        return result;
    }
}
