using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Forecast233(Lab38 lab, string output, string recording, bool stress = false)
    {
        var archive = Read199<JsonElement>(recording);
        var tape = archive.GetProperty("Tape").Deserialize<Tape48>(Json)!;
        var reviews = archive.GetProperty(stress ? "Decisions" : "Live").Deserialize<StateDecision44[]>(Json)!;
        var physics = stress ? GamePhysics232.Find("B") : RaceModel233("B");
        var g = Plant233(lab, physics, Exact233);
        var bounded = Plant233(lab, physics, Bounded233);
        var proof = Replay48(lab, g, tape);
        var f = proof.Motion.Flight;
        var plan = Basis233(lab);
        var guide = Autonomous48(lab).Proposal;
        var setup = plan.Route with { PreviewMeters = plan.Route.PreviewMeters + guide.Preview,
            Damping = plan.Route.Damping + guide.Damping, LeadMeters = plan.Route.LeadMeters + guide.Lead };
        var examples = stress ? reviews.Where(r => r.RecoveryAttempts > 0)
            .OrderByDescending(r => r.ForecastSteps).Take(14).OrderBy(r => r.Time).ToArray() :
            reviews.OrderByDescending(r => r.Milliseconds).Take(12)
            .Concat(reviews.OrderByDescending(r => r.ForecastSteps).Take(8))
            .Concat(reviews.Where((_, i) => i % 93 == 11)).DistinctBy(x => x.Time).OrderBy(x => x.Time).ToArray();
        var cases = examples.Select(review =>
        {
            int i = Array.FindLastIndex(f.Steps, step => step.After.Time <= review.Time + 1e-10);
            var start = i < 0 ? new Start47(tape.Seed, [], tape.Clock, null, tape.Clock.Review!.Anchor!.Value) :
                AtReview48(proof, tape.Clock, i);
            var at = start.Seed;
            var opening = guide.Opening!;
            double blend = Smooth37((at.Distance - opening.Handoff) / 14);
            var p = blend >= 1 ? setup : setup with
            {
                StraightKph = opening.PeakKph + blend * (setup.StraightKph - opening.PeakKph),
                TurnAcceleration = opening.TurnAcceleration + blend * (setup.TurnAcceleration - opening.TurnAcceleration),
                LeanScale = opening.LeanScale + blend * (setup.LeanScale - opening.LeanScale),
                LeadMeters = opening.Lead + blend * (setup.LeadMeters - opening.Lead),
                PreviewMeters = opening.Preview + blend * (setup.PreviewMeters - opening.Preview),
                SupportReserve = opening.Support * (1 - blend)
            };
            var exact = Choose44(lab, g, lab.Engine(g), H36Footprint, at, start.Last, start.Queue, p, plan);
            var screened = Choose44(lab, bounded, lab.Engine(bounded), H36Footprint, at, start.Last, start.Queue, p, plan);
            var truth = Validate(exact);
            var result = Validate(screened);
            return new { Review = review, at.State, Pending = start.Queue.Skip(at.State.Next), Base = exact, Bounded = screened,
                ReferenceVerified = truth, BoundedVerified = result, MissedViable = truth && !result,
                ActionChanged = exact.Command != screened.Command };

            bool Validate(Choice44 choice) => choice.Command is { } q &&
                Window38(lab, g, lab.Engine(g), at, Submit38(at, start.Queue, q), BrakeReaction44,
                    H36Footprint, exact: true, forecast: true).Stop == "verified interval";
        }).ToArray();
        string filename = stress ? $"stress-{tape.Name}.json" : "matched-forecast.json";
        Save(Path.Combine(output, filename), new
        {
            Cases = cases, PredictorRejectsOnItsOwn = 0, MissedViable = cases.Count(x => x.MissedViable),
            ActionChanges = cases.Count(x => x.ActionChanged), Source = tape.Name,
            CommonPolicy = guide.Id, StressSample = stress
        });
    }

    private static void MeshLap233(Lab38 lab, string output)
    {
        var basis = Basis233(lab);
        var reference = Autonomous48(lab);
        double finish = Frame.LapMeters + PostMarkerMeters43;
        var rows = new[] { .0025, .005, .010, .020 }.Select(dt =>
        {
            var g = Plant233(lab, RaceModel233("B"), Exact233 with { NominalStepSeconds = dt });
            var seed = Seed233(lab, g);
            var start = seed with { Clock = seed.Clock with { StepTicks = Clock46.Tick(dt) } };
            var watch = Stopwatch.StartNew();
            var run = RunLine47(lab, g, basis, start, reference.Proposal, finish);
            var wall = watch.Elapsed.TotalSeconds;
            var f = run.Motion.Flight;
            var clock = start.Clock with { FinishMeters = finish };
            var tape = Capture229(lab, g, "mesh-lap", clock, run);
            var replay = Replay48(lab, g, tape);
            var lap = f.Final.Distance >= Frame.LapMeters ? Lap44(lab, g, run.Motion, 0) : null;
            return new { Dt = dt, Wall = wall, run.ControllerCpu, run.IntegrationCpu, f.Stop, Lap = lap,
                Full = f.Final.Distance >= finish, Tape = tape, Motion = Digest46(lab, g, clock, replay),
                Balance = Balance46(f, g), MaxAcceptedDt = f.Steps.Select(r => r.Plan.Duration).DefaultIfEmpty().Max(),
                StepCounts = f.Steps.GroupBy(s => Math.Round(s.Plan.Duration, 6)).OrderBy(x => x.Key)
                    .Select(x => new { Seconds = x.Key, Count = x.Count() }) };
        }).ToArray();
        Save(Path.Combine(output, "mesh-lap.json.gz"), rows, true);
    }

    private static void NativeControl233(string output)
    {
        const double step = .01;
        var rows = new[] { true, false, false, true }.Select(response =>
        {
            var scenario = Scenarios.B(response);
            using var world = new WorldRunner(scenario.Riders);
            long before = ThreadTicks43(), wall = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
            var result = world.Run(scenario.Name, step, scenario.DurationSeconds);
            return new { ResponseEnabled = response, WallSeconds = Stopwatch.GetElapsedTime(wall).TotalSeconds,
                CpuSeconds = (ThreadTicks43() - before) / 1e7, AllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - bytes,
                result.Work, result.Contacts.Count };
        }).ToArray();
        Save(Path.Combine(output, "native-control.json"), new { Architecture = "Existing shared-world contact control",
            ExperimentalPlant = false, Step = step, MatchedScenario = "Scenarios.B response on/off", Runs = rows });
    }
}
