using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static double Seconds236(long ticks) => ticks / 1e7;
    private sealed record MechanicalCase236(string Name, Start47 Start, Command215 Request, double Seconds, bool Standing = false);
    private sealed record ValidationState236(double Elapsed, double Station, double X, double Y, double Kph,
        double Rpm, double RearOmega, double FrontN, double RearN, double RearSlip, double Roll, double RollRate,
        double Steer, double Curvature, double Yaw, double VelocityHeading, Vec215 Rider, double TyreJoules,
        double DissipationJoules, double Boundary, double Ground);

    private static void Validate236(Lab38 lab, string output, Window48 w, Vec215 seat, ReducedPlant236.Parameters parameters,
        SourceMotion236 nominal, SourceMotion236 matched, SourceMotion236 b, SourceMotion236 high, SourceMotion236 faster)
    {
        var g = Carrier234(lab);
        var r = new ReducedPlant236(g, seat, lab.Fixture.Release, parameters);
        Start47 At(SourceMotion236 source, double station)
        {
            var f = source.Replay.Motion.Flight;
            int k = Reviews48(source.Replay, source.Tape.Clock).MinBy(i => Math.Abs(f.Distances[i] - station));
            return AtReview48(source.Replay, source.Tape.Clock, k);
        }
        Start47 AtSpeed(SourceMotion236 source, double speed, double from, double until)
        {
            var f = source.Replay.Motion.Flight;
            int k = Reviews48(source.Replay, source.Tape.Clock).Where(i => f.Distances[i] >= from && f.Distances[i] <= until)
                .MinBy(i => Math.Abs(Speed38(f.Steps[i].After, g) - speed));
            return AtReview48(source.Replay, source.Tape.Clock, k);
        }
        var speed60 = AtSpeed(nominal, 60, w.Start, w.Exit);
        var speed80 = AtSpeed(nominal, 80, w.Exit + 6, w.Entry - 10);
        var bEarly = At(b, w.Exit + 17);
        var ready = At(matched, w.Exit - 9);
        var next = At(matched, w.Entry + 23);
        var slide = At(b, w.Entry + 47);
        var exit = At(matched, w.NextExit - 2);
        var h110 = ReviewAt236(high, HighRoot236(lab, 110));
        var h120 = ReviewAt236(faster, HighRoot236(lab, 120));
        var launchPoint = Frame.At(w.Exit + 18, 5);
        var standing = NominalSupport216.PassiveEquilibrium(g, lab.Fixture.Rest(g, NominalSupport216), Gravity216);
        standing = standing with { Center = new(launchPoint.Position.X, launchPoint.Position.Y, standing.Center.Z),
            Pose = Attitude215.Pose(launchPoint.Road.Heading, standing.Pose.Pitch, 0), Crank = g.Base.CrankInertia * 4_800 * Math.PI / 30,
            Command = new(new(0, .35f), default) };
        standing = g.WithRates(standing, default, default);
        var launch = new Start47(new(standing, w.Exit + 18), [],
            new(0, Clock46.Tick(.0025), Clock46.Tick(2), null, true, new([], 0), 2), null, 0);
        var cases = new[] {
            Probe("60-kph-transition", speed60, .45f, 0, 0, .65),
            Probe("80-kph-full-drive", speed80, 1, 0, 0, .75),
            Probe("80-kph-partial-drive", speed80, .50f, 0, 0, .75),
            Probe("80-kph-closed-throttle", speed80, 0, 0, 0, .75),
            Probe("early-forward-reference", ready, .68f, 0, 0, .85),
            Probe("early-forward", ready, .68f, 0, .20, .85),
            Probe("late-forward-reference", bEarly, .92f, 0, 0, .60),
            Probe("late-forward", bEarly, .92f, 0, .20, .60),
            Probe("front-unload", bEarly, 1, 0, 0, .60),
            Probe("front-load-recovery", bEarly, .08f, 0, 0, .60),
            Probe("negative-countersteer", h110, .30f, -.012, 0, .50),
            Probe("positive-steer-pair", h110, .30f, .012, 0, .50),
            Probe("120-kph-preparation", h120, .25f, -.012, .08, .50),
            Probe("slide-initiation", next, .25f, .010, .015, .70),
            Probe("established-powered-slide", slide, .54f, 0, .015, .65),
            Probe("exit-acceleration", exit, .77f, 0, .045, .72),
            Probe("standing-full-launch", launch, 1, 0, .045, 1.80) with { Standing = true },
            Probe("standing-partial-launch", launch, .70f, 0, .075, 1.30) with { Standing = true }
        };
        var validation = cases.Select(x => Measure(x)).ToArray();
        Save(Path.Combine(output, "matched-mechanics.json.gz"), new { Validation = validation, Convention =
            "The original exact-C physical state is projected once per case. Pending canonical actions and new actuator requests share the same 50 ms activation." }, true);
        Console.WriteLine($"R mechanical validation: {validation.Length} C/R pairs");

        // Serial benchmark on equal, independently accepted simulated intervals. The
        // repeated trajectory is immutable. No optimization or file output is timed.
        const double benchmarkSpeed = 80 / 3.6;
        var tangent = new Vec215(Math.Cos(launchPoint.Road.Heading), Math.Sin(launchPoint.Road.Heading), 0);
        var rolling = g.WithRates(standing with { Momentum = tangent * (g.Base.Mass * benchmarkSpeed),
            Crank = g.Base.CrankInertia * lab.Fixture.Ratio * benchmarkSpeed / g.Base.Radius,
            Wheel = g.Base.WheelInertia * benchmarkSpeed / g.Base.Radius,
            Command = new(new(0, .23f), default) }, default, default);
        var beginning = launch with { Seed = new(rolling, launch.Seed.Distance) };
        var bench = Probe("80-kph-equilibrium-coast", beginning, 0, 0, 0, .60);
        Timing(bench, 1);
        var timings = Timing(bench, 24);
        Save(Path.Combine(output, "same-host-cost.json"), timings);
        var sensitivities = new[]
        {
            parameters,
            parameters with { Friction = .87 * parameters.Friction },
            parameters with { SoilShare = .08 },
            parameters with { LoadTimeSeconds = .065, LoadExponent = .12 }
        }.Select((setting, i) =>
        {
            var mechanical = cases.Single(x => x.Name == "120-kph-preparation");
            var reduced = new ReducedPlant236(g, seat, lab.Fixture.Release, setting);
            var initial = reduced.Map(g, mechanical.Start.Seed.State, mechanical.Start.Last);
            var queue = Submit38(mechanical.Start.Seed, mechanical.Start.Queue, mechanical.Request);
            var rr = RunReduced236(lab, reduced, initial, mechanical.Start.Seed.Distance, queue, .010,
                initial.Time + mechanical.Seconds, null);
            return new { Id = i, setting, rr.Stop, rr.Cost, Result = ReportR(rr) };
        }).ToArray();
        Save(Path.Combine(output, "parameter-sensitivity.json"), sensitivities);

        object Timing(MechanicalCase236 item, int reps)
        {
            var root = item.Start;
            double end = root.Seed.State.Time + item.Seconds;
            var queue = Submit38(root.Seed, root.Queue, item.Request);
            var clock = End229(root.Clock, end);
            var rInitial = r.Map(g, root.Seed.State, root.Last);
            var exact = new List<object>();
            var reduced = new List<Cost236>();
            var rt = new List<string>();
            var ct = new List<string>();
            for (int i = 0; i < reps; i++)
            {
                var costs = new GameCost232();
                long allocation = GC.GetAllocatedBytesForCurrentThread();
                long wall = Stopwatch.GetTimestamp(), cpu = ThreadTicks43();
                GameCost232.Current = costs;
                CanonicalRun46 c;
                try { c = Shoot236(lab, g, root, clock, "cost-exact", queue); }
                finally { GameCost232.Current = null; }
                double total = Seconds236(ThreadTicks43() - cpu);
                double spent = Stopwatch.GetElapsedTime(wall).TotalSeconds;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
                var fly = c.Motion.Flight;
                if (fly.Final.State.Time < end - 1e-8) throw new InvalidDataException("C runtime benchmark clipped its interval.");
                ct.Add(Hash46(fly.Steps.Select(s => s.After)));
                exact.Add(new { PlantAndGeometryCpu = c.IntegrationCpu, ControllerCpu = c.ControllerCpu, Wall = spent,
                    TotalCpu = total, AllocatedBytes = bytes, Steps = fly.Steps.Length, Costs = costs.Receipt() });
                var trial = RunReduced236(lab, r, rInitial, root.Seed.Distance, queue, .010, end, null);
                if (trial.End.Time < end - 1e-8) throw new InvalidDataException("R runtime benchmark clipped its interval.");
                rt.Add(trial.Digest);
                reduced.Add(trial.Cost);
            }
            return new { item.Name, item.Seconds, Repetitions = reps, AllCompleted = true, C = exact, R = reduced,
                CExact = ct.Distinct().Count() == 1, RExact = rt.Distinct().Count() == 1,
                Host = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"),
                Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription };
        }

        object Measure(MechanicalCase236 x)
        {
            var at = x.Start;
            var queue = Submit38(at.Seed, at.Queue, x.Request);
            double until = at.Seed.State.Time + x.Seconds;
            var clock = End229(at.Clock, until);
            var exact = Shoot236(lab, g, at, clock, x.Name, queue, allowStandingLaunch: x.Standing);
            var tape = Capture229(lab, g, x.Name, clock, exact);
            var proofC = x.Standing ? Shoot236(lab, g, at, clock, x.Name, tape.Tape, allowStandingLaunch: true)
                : Replay48(lab, g, tape);
            if (!SameMotion46(tape.Expected, Digest46(lab, g, clock, proofC)))
                throw new InvalidDataException($"Launch replay drift in {x.Name}.");
            var fly = proofC.Motion.Flight;
            var eq = r.Map(g, at.Seed.State, at.Last);
            var resolutions = new[] { .005, .010, .020 }.Select(mesh =>
            {
                var trial = RunReduced236(lab, r, eq, at.Seed.Distance, queue, mesh, until, null);
                var proof = RunReduced236(lab, r, eq, at.Seed.Distance, trial.Commands, mesh, until, null);
                if (trial.Digest != proof.Digest || trial.End != proof.End || trial.MinimumBoundary != proof.MinimumBoundary ||
                    trial.MinimumGround != proof.MinimumGround)
                    throw new InvalidDataException($"R command replay differs for {x.Name} at {mesh}.");
                return new { Mesh = mesh, trial.Stop, State = ReportR(trial), trial.Cost,
                    CommandOnly = true, Exact = true, trial.Digest, trial.End, trial.FinalForces, Profile = trial.Motion };
            }).ToArray();
            var cProfile = RecordC236(lab, g, fly, at.Seed, w, 4);
            var last = fly.Steps.LastOrDefault();
            ValidationState236 CState()
            {
                var s = fly.Final.State;
                var m = g.Motion(s);
                return new(s.Time - at.Seed.State.Time, fly.Final.Distance, s.Center.X, s.Center.Y, Speed38(s, g),
                    (s.Crank / g.Base.CrankInertia - m.BodyRate.Y) * 30 / Math.PI, s.Wheel / g.Base.WheelInertia - m.BodyRate.Y,
                    last?.Forces.Front.Normal ?? at.Last?.Front.Normal ?? 0, last?.Forces.Rear.Normal ?? at.Last?.Rear.Normal ?? 0,
                    last?.Forces.RearSlip ?? 0, s.Pose.Roll, RollRate36(s, m.BodyRate), s.Steer,
                    last is null ? 0 : Inward229(g, last) / Math.Max(1e-7, Math.Pow(Speed38(s, g) / 3.6, 2)), s.Pose.Yaw,
                    Heading38(s), s.Rider, cProfile.Score.TyreLossJoules, cProfile.Score.LossJoules, fly.Boundary, fly.Ground);
            }
            return new { x.Name, x.Seconds, at.Seed, LastForces = at.Last, Pending = at.Queue.Skip(at.Seed.State.Next),
                x.Request, x.Standing, RInitial = eq, C = new { Exact = true, CommandOnly = true, Tape = tape, State = CState(),
                    fly.Stop, fly.Final, cProfile.Profile, exact.IntegrationCpu }, R = resolutions };
        }

        MechanicalCase236 Probe(string name, Start47 at, float drive, double steer, double forward, double duration)
        {
            var active = at.Seed.State.Command;
            var c = active with
            {
                Bike = new((float)Math.Clamp(active.Bike.SteeringRadians + steer, -.37, .37), drive),
                Target = active.Target with { X = Math.Clamp(active.Target.X + forward, -.22, .22) }
            };
            return new(name, at, c, duration);
        }

        static ValidationState236 ReportR(ReducedRun236 trial)
        {
            var end = trial.End;
            var f = trial.FinalForces;
            return new(end.Time - trial.Initial.Time, trial.Station, end.XY.X, end.XY.Y,
                end.Velocity.Norm * 3.6, end.Engine * 30 / Math.PI, end.Wheel, f?.FrontN ?? end.FrontLoad,
                f?.RearN ?? 0, f?.RearSlip ?? 0, end.Roll, end.RollRate, end.Steer, f?.Curvature ?? 0, end.Yaw,
                Math.Atan2(end.Velocity.Y, end.Velocity.X), end.Rider, trial.Motion.Sum(x => x.TyreWatts * x.Step),
                trial.Motion.Sum(x => x.LossWatts * x.Step), trial.MinimumBoundary, trial.MinimumGround);
        }
    }
}
