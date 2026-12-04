using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Runtime236(Lab38 lab, string output, string reducedOutput)
    {
        var g = Carrier234(lab);
        var nominal = Nominal236(lab);
        var matched = Matched236(lab);
        var root = ReviewAt236(nominal, matched.Tape.Seed);
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = root.Seed.Distance };
        var settings = new ReducedPlant236.Parameters(Grip236(g.Base.Mass), lab.Fixture.Ratio,
            SteeringRate: Steering217.SteeringRateRadiansPerSecond);
        var seated = NominalSupport216.SeatedReference(g, Gravity216);
        var r = new ReducedPlant236(g, seated, lab.Fixture.Release, settings);
        var feedback = ReadPlain214<JsonElement>(Path.Combine(reducedOutput, "feedback.json"));
        var chosen = feedback.GetProperty("Selected").GetString();
        var tune = feedback.GetProperty("Trials").EnumerateArray().Single(t => t.GetProperty("Name").GetString() == chosen)
            .GetProperty("Feedback").Deserialize<Feedback236>(Json)!;
        var begin = root.Seed.State.Time;
        var clock = End229(root.Clock, begin + 22, w.Finish);
        long b = GC.GetAllocatedBytesForCurrentThread(), wall = Stopwatch.GetTimestamp(), cpu = ThreadTicks43();
        var c = RunLine47(lab, g, Basis233(lab), root with { Clock = clock }, Autonomous48(lab).Proposal, w.Finish);
        double totalC = Seconds236(ThreadTicks43() - cpu), wallC = Stopwatch.GetElapsedTime(wall).TotalSeconds;
        long bytesC = GC.GetAllocatedBytesForCurrentThread() - b;
        var proofC = Capture229(lab, g, "A-live-refine-10", clock, c);
        var reC = Replay48(lab, g, proofC);
        var r0 = r.Map(g, root.Seed.State, root.Last);
        var liveR = RunReduced236(lab, r, r0, root.Seed.Distance, root.Queue, .010, begin + 22, w.Finish,
            root.ReviewAnchor, (s, station, road, f) => FeedbackAction236(s, station, road, f, tune, g, settings));
        var reR = RunReduced236(lab, r, r0, root.Seed.Distance, liveR.Commands, .010, begin + 22, w.Finish,
            root.ReviewAnchor);
        if (liveR.End != reR.End || reR.Digest != liveR.Digest) throw new InvalidDataException("Runtime R replay mismatch.");
        var metricC = RecordC236(lab, g, reC.Motion.Flight, root.Seed, w, 10);
        var metricR = Summarize236(liveR.Motion, r0.Time, root.Seed.Distance, r0.XY, liveR.MinimumBoundary,
            liveR.MinimumGround, liveR.Stop, w, 5);
        Save(Path.Combine(output, "matched-live.json.gz"), new
        {
            A = new { Exact = true, CommandOnly = true, Tape = proofC, metricC.Score, metricC.Profile, Wall = wallC,
                TotalCpu = totalC, AllocatedBytes = bytesC, Timing = Timing234(c.Decisions), c.ControllerCpu, c.IntegrationCpu },
            C = new { Exact = true, CommandOnly = true, r0, RReviewAnchor = root.ReviewAnchor, Tape = liveR.Commands,
                metricR.Score, metricR.Profile, liveR.Cost, liveR.Digest, liveR.Energy },
            EqualCompleteHorizon = metricC.Score.Time is not null && metricR.Score.Time is not null
        }, true);

        // Independently configured rolling-equilibrium diagnostics. These initial
        // conditions check the model response at 60 and 130; they make no racing claim.
        var centre = Frame.At(w.Exit + 12, 4.8);
        var direction = new Vec215(Math.Cos(centre.Road.Heading), Math.Sin(centre.Road.Heading), 0);
        var rest = NominalSupport216.PassiveEquilibrium(g, lab.Fixture.Rest(g, NominalSupport216), Gravity216);
        var summary = new[] { (66d, .72f), (118d, 0f), (130d, .32f), (130d, .0f) }.Select((test, i) =>
        {
            double speed = test.Item1 / 3.6;
            var seeded = g.WithRates(rest with { Time = 2,
                Center = new(centre.Position.X, centre.Position.Y, rest.Center.Z),
                Pose = Attitude215.Pose(centre.Road.Heading, rest.Pose.Pitch, 0),
                Momentum = direction * (speed * g.Base.Mass), Wheel = g.Base.WheelInertia * speed / g.Base.Radius,
                Crank = g.Base.CrankInertia * speed / g.Base.Radius * lab.Fixture.Ratio,
                Steer = 0, Command = new(new(0, .26f), default) }, default, default);
            double until = seeded.Time + .55;
            var seed = new Checkpoint38(seeded, w.Exit + 12);
            var fixedClock = new ClockPlan46(0, Clock46.Tick(.0025), Clock46.Tick(until), null, true, new([], 2), until);
            var prepare = new Start47(seed, [], fixedClock, null, 2);
            var command = seeded.Command with { Bike = new(0, test.Item2) };
            var queue = Submit38(seed, [], command);
            string id = $"held-{i}";
            var cTrial = Shoot236(lab, g, prepare, fixedClock, id, queue);
            var tape = Capture229(lab, g, id, fixedClock, cTrial);
            Replay48(lab, g, tape);
            var rInitial = r.Map(g, seeded, null);
            var reduced = RunReduced236(lab, r, rInitial, seed.Distance, queue, .010, until, null);
            var verified = RunReduced236(lab, r, rInitial, seed.Distance, reduced.Commands, .010, until, null);
            if (verified.End != reduced.End || verified.Digest != reduced.Digest) throw new InvalidDataException("R held mismatch.");
            var cf = cTrial.Motion.Flight;
            var m = RecordC236(lab, g, cf, seed, w, 10);
            return new { Id = id, StartKph = test.Item1, RequestedDrive = test.Item2, Until = until,
                C = new { Tape = tape, CommandOnly = true, cf.Stop, m.Profile, FinalSpeedKph = Speed38(cf.Final.State, g),
                    cf.Final, m.Score, cTrial.IntegrationCpu },
                R = new { Root = reduced.Initial, Tape = reduced.Commands, CommandOnly = true, reduced.End,
                    reduced.Stop, FinalSpeedKph = reduced.End.Velocity.Norm * 3.6, reduced.Cost, reduced.Motion, reduced.Energy,
                    Exact = true, reduced.Digest, reduced.MinimumBoundary, reduced.MinimumGround }
            };
        }).ToArray();
        Save(Path.Combine(output, "independent-rolling-checks.json.gz"), new { Summary = summary }, true);
    }
}
