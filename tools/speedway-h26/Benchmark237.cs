using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Benchmark237(Lab38 lab, Geometry215 g, Vec215 seated, ReducedPlant236.Parameters parameters,
        (string Name, ReducedPlant236.Variant237? Variant)[] models, Mechanical237[] cases, Window48 w, string output)
    {
        var rest = NominalSupport216.PassiveEquilibrium(g, lab.Fixture.Rest(g, NominalSupport216), Gravity216);
        var spot = Frame.At(w.Exit + 18, 5);
        var forward = new Vec215(Math.Cos(spot.Road.Heading), Math.Sin(spot.Road.Heading), 0);
        const double speed = 80 / 3.6;
        var source = g.WithRates(rest with { Center = new(spot.Position.X, spot.Position.Y, rest.Center.Z),
            Pose = Attitude215.Pose(spot.Road.Heading, rest.Pose.Pitch, 0), Momentum = forward * (g.Base.Mass * speed),
            Crank = g.Base.CrankInertia * parameters.GearRatio * speed / g.Base.Radius,
            Wheel = g.Base.WheelInertia * speed / g.Base.Radius, Command = new(new(0, .23f), default) }, default, default);
        var seed = new Checkpoint38(source, w.Exit + 18);
        var baseClock = new ClockPlan46(0, Clock46.Tick(.0025), Clock46.Tick(.60), null, true, new([], 0), .60);
        var baseStart = new Start47(seed, [], baseClock, null, 0);
        var queue = Submit38(seed, [], source.Command with { Bike = new(0, 0f) });
        var coast = new Mechanical237("coast-equilibrium", Capture229(lab, g, "coast-equilibrium", baseClock,
            Shoot236(lab, g, baseStart, baseClock, "coast-equilibrium", queue)), null, .60, false, "benchmark", []);
        var throttleQueue = Submit38(seed, [], source.Command with { Bike = new(0, .82f) });
        var throttle = new Mechanical237("straight-equilibrium", Capture229(lab, g, "straight-equilibrium", baseClock,
            Shoot236(lab, g, baseStart, baseClock, "straight-equilibrium", throttleQueue)), null, .60, false, "benchmark", []);
        var samples = new[] { coast, throttle, cases.Single(x => x.Id == "standing-full-launch"),
            cases.Single(x => x.Id == "positive-steer-pair"), cases.Single(x => x.Id == "established-powered-slide") };
        var intervals = new[] { .005, .010, .020 };
        var proof = new List<object>();
        foreach (var x in samples)
        {
            var root = x.Tape.Seed;
            double initial = root.State.Time;
            var at = new Start47(root, Prefix234(x.Tape, initial), x.Tape.Clock, x.Last, x.Tape.Clock.Review!.Anchor!.Value);
            var variants = models.Select(m => (m.Name, Plant: new ReducedPlant236(g, seated, lab.Fixture.Release, parameters, m.Variant))).ToArray();
            var ceiling = Shoot236(lab, g, at, End229(x.Tape.Clock, initial + x.Seconds), x.Id, x.Tape.Tape,
                allowStandingLaunch: x.Standing).Motion.Flight.Final.State.Time - initial;
            var prechecks = variants.SelectMany(v => intervals.Select(mesh =>
            {
                var state = v.Plant.Map(g, root.State, x.Last);
                var run = RunReduced236(lab, v.Plant, state, root.Distance, x.Tape.Tape, mesh, initial + x.Seconds, null);
                return new { v.Name, Mesh = mesh, Elapsed = run.End.Time - initial, run.Stop };
            })).ToArray();
            double min = Math.Min(ceiling, prechecks.Min(v => v.Elapsed));
            double accepted = Math.Floor((min + 1e-8) / .02) * .02;
            if (accepted < .02)
            {
                proof.Add(new { x.Id, Requested = x.Seconds, Accepted = 0, CElapsed = ceiling, Prechecks = prechecks });
                continue;
            }

            int count = x.Id == "coast-equilibrium" ? 24 : 6;
            var cTimes = new List<object>();
            for (int i = 0; i < count; i++)
            {
                var clock = End229(x.Tape.Clock, initial + accepted);
                long started = Stopwatch.GetTimestamp(), cpu = ThreadTicks43(), bytes = GC.GetAllocatedBytesForCurrentThread();
                var counters = new GameCost232();
                CanonicalRun46 run;
                GameCost232.Current = counters;
                try { run = Shoot236(lab, g, at, clock, x.Id, x.Tape.Tape, allowStandingLaunch: x.Standing); }
                finally { GameCost232.Current = null; }
                double wallC = Stopwatch.GetElapsedTime(started).TotalSeconds;
                double thread = Seconds236(ThreadTicks43() - cpu);
                long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
                var f = run.Motion.Flight;
                if (f.Final.State.Time < initial + accepted - 1e-9) throw new InvalidDataException("C benchmark common clock clipped.");
                cTimes.Add(new { TotalCpu = thread, Wall = wallC, Allocated = allocated, PlantAndGeometryCpu = run.IntegrationCpu,
                    ControllerCpu = run.ControllerCpu, Steps = f.Steps.Length, Work = counters.Receipt() });
            }
            var rTimes = variants.SelectMany(v => intervals.Select(mesh =>
            {
                var mapped = v.Plant.Map(g, root.State, x.Last);
                var repetitions = Enumerable.Range(0, count).Select(_ =>
                {
                    var r = RunReduced236(lab, v.Plant, mapped, root.Distance, x.Tape.Tape, mesh, initial + accepted, null);
                    if (r.End.Time < initial + accepted - 1e-9) throw new InvalidDataException("R benchmark common clock clipped.");
                    return new { r.Cost, r.Digest, r.End };
                }).ToArray();
                if (repetitions.Select(r => r.Digest).Distinct().Count() != 1)
                    throw new InvalidDataException("R timing repeat changed mechanical state.");
                return new { v.Name, Mesh = mesh, Repetitions = repetitions };
            })).ToArray();
            proof.Add(new { x.Id, Requested = x.Seconds, Accepted = accepted, CElapsed = ceiling,
                Repetitions = count, C = cTimes, R = rTimes, Prechecks = prechecks, AllAccepted = true });
        }
        Save(Path.Combine(output, "same-host.json.gz"), new { Workloads = proof,
            Host = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"),
            Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription }, true);
    }
}
