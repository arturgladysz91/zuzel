using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Lateral238(double Margin, double Outward, double OutwardAcceleration, double ReactionTravel,
        double InwardCapacity, double BrakeMeters, double FootprintReserve, double Surplus, double PendingSteering,
        double Roll, double YawError, double TurnBuildSeconds);
    private sealed record RecourseTune238(string Id, int Root, bool Predictive, double Blend, double LeadMeters, double Boost,
        double TurnDrive, double CounterSteer, double BuildSteer, double Forward, double Lateral, double Vertical, double Foot);
    private sealed record RecourseRow238(RecourseTune238 Plan, Metrics48 Bend, double LinkedElapsed, double Station,
        double TerminalOutward, double TerminalSurplus, double Corridor, string Stop, string Commands, int Steps);

    private static void Recourse238(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var sources = new[] { "D-54", "A-0", "Settled-27" }.Select(name => LoadPublished238(lab, name, g)).ToArray();
        var previous = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = sources[0].Tape.Seed.Distance };
        var bend = Shift231(previous, 1) with { Start = previous.Finish };
        var handoff = new[] { bend.Entry - 45, bend.Entry - 30, bend.Entry - 14 };
        var d = sources[0].Replay.Motion.Flight;
        var roots = handoff.Select(target => AtReview48(sources[0].Replay, sources[0].Tape.Clock,
            Reviews48(sources[0].Replay, sources[0].Tape.Clock).First(i => d.Distances[i] >= target))).ToArray();
        var guide = sources.Select(x => x.Replay.Motion.Flight).ToArray();
        var baselines = sources.Select((x, i) => new { x.Id, Metrics = Observe48(g, x.Replay, bend),
            Trace = RecordC236(lab, g, guide[i], x.Tape.Seed, bend, 5).Score,
            Review = Track238(lab, g, x, previous.NextExit - 12) }).ToArray();
        Save(Path.Combine(output, "archived-viability.json.gz"), new { Previous = previous, Bend = bend, Forks = roots, Baselines = baselines }, true);

        var plans = Enumerable.Range(0, 96).Select(i =>
        {
            int pair = i / 2;
            double U(int radix) => Radical47(pair + 1, radix);
            return new RecourseTune238($"D238-{i:00}", pair % roots.Length, i % 2 == 1,
                .33 + .67 * U(2), 8 + 34 * U(3), .16 + .66 * U(5), .12 + .64 * U(7),
                .090 * (2 * U(11) - 1), .085 * (2 * U(13) - 1), .16 * (U(17) - .32),
                .16 * (U(19) - .77), -.12 * U(23), U(29));
        }).ToArray();
        var pool = new List<(RecourseRow238 Row, Start47 Start, ClockPlan46 Clock, CanonicalRun46 Run)>();
        foreach (var group in plans.GroupBy(x => x.Root))
        {
            var results = group.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(plan => Evaluate(plan, roots[plan.Root])).ToArray();
            pool.AddRange(results);
            Console.WriteLine($"D-54 review {group.Key}: {results.Length} propagated, {results.Count(x => x.Row.Bend.Completed)} complete");
        }
        var screen = pool.ToArray();
        if (screen.Select(x => x.Row.Commands).Distinct().Count() < 60)
            throw new InvalidDataException("Fewer than 60 distinct actual D-54 command sequences.");
        var survivors = Ranked(screen).Take(3).ToArray();
        for (int n = 0; n < survivors.Length; n++)
        {
            var parent = survivors[n];
            var path = parent.Run.Motion.Flight;
            int[] eligible = Reviews48(parent.Run, parent.Clock).Where(i => path.Distances[i] >= bend.Entry - 8 &&
                path.Distances[i] <= Math.Min(path.Final.Distance - 4, bend.Entry + 13)).ToArray();
            if (eligible.Length == 0) continue;
            var at = AtReview48(parent.Run, parent.Clock, eligible[eligible.Length / 2]);
            var children = Enumerable.Range(0, 8).Select(i => parent.Row.Plan with
            {
                Id = $"recourse-{n}-{i}", Predictive = i % 2 == 0,
                CounterSteer = parent.Row.Plan.CounterSteer + .05 * (Radical47(i + 1, 2) - .5),
                BuildSteer = parent.Row.Plan.BuildSteer + .11 * (Radical47(i + 1, 3) - .5),
                TurnDrive = .15 + .63 * Radical47(i + 1, 5), Lateral = -.11 * Radical47(i + 1, 7),
                Foot = Radical47(i + 1, 11)
            }).AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(plan => Evaluate(plan, at)).ToArray();
            pool.AddRange(children);
        }
        var selected = Ranked(pool).Take(5).Concat(pool.OrderByDescending(x => x.Row.Bend.PeakKph).Take(3))
            .Concat(pool.OrderByDescending(x => x.Row.Corridor).Take(2)).DistinctBy(x => x.Row.Plan.Id).ToArray();
        foreach (var x in selected)
        {
            var tape = Capture229(lab, g, x.Row.Plan.Id, x.Clock, x.Run);
            var proof = Replay48(lab, g, tape);
            var replay = Digest46(lab, g, x.Clock, proof);
            if (!SameMotion46(tape.Expected, replay) || tape.Expected.Boundary != replay.Boundary || tape.Expected.Ground != replay.Ground)
                throw new InvalidDataException("D-54 continuation replay drift.");
            var profile = RecordC236(lab, g, proof.Motion.Flight, x.Start.Seed, bend, 3);
            Save(Path.Combine(output, x.Row.Plan.Id + ".json.gz"), new { x.Row, Tape = tape, Replay = replay, x.Start.Last,
                profile.Profile, profile.Score, Refusal = x.Run.Rejected,
                Reviews = Track238(lab, g, new(x.Row.Plan.Id, g, tape, proof), x.Start.Seed.Distance) }, true);
        }
        Save(Path.Combine(output, "recourse-summary.json"), new { Initial = screen.Length,
            Unique = screen.Select(x => x.Row.Commands).Distinct().Count(), Forks = roots.Select(x => x.Seed), Rows = pool.Select(x => x.Row),
            Archived = selected.Select(x => x.Row.Plan.Id), Baselines = baselines.Select(x => new { x.Id, x.Metrics, x.Trace }) });

        static IOrderedEnumerable<(RecourseRow238 Row, Start47 Start, ClockPlan46 Clock, CanonicalRun46 Run)> Ranked(
            IEnumerable<(RecourseRow238 Row, Start47 Start, ClockPlan46 Clock, CanonicalRun46 Run)> rows) => rows
            .OrderByDescending(x => x.Row.Bend.Completed).ThenBy(x => x.Row.Bend.Completed ? x.Row.LinkedElapsed : double.PositiveInfinity)
            .ThenByDescending(x => x.Row.Station).ThenByDescending(x => x.Row.TerminalSurplus);

        (RecourseRow238 Row, Start47 Start, ClockPlan46 Clock, CanonicalRun46 Run) Evaluate(RecourseTune238 plan, Start47 at)
        {
            var clock = End229(at.Clock, sources[0].Tape.Seed.State.Time + 32, bend.Finish);
            var world = new Propagator46(lab, g, clock, at.Seed);
            var queue = new List<Activation215>(at.Queue);
            var tape = queue.ToArray();
            int slot = (int)Math.Round((at.Seed.State.Time - at.ReviewAnchor) / Cadence38);
            double review = at.ReviewAnchor + slot * Cadence38;
            Forces215? previousForce = at.Last;
            Lateral238? lastRisk = null;
            double? lastOutward = null;
            while (!world.Done)
            {
                if (world.State.State.Time >= review - ReviewTolerance46)
                {
                    var atReview = world.State;
                    previousForce = world.Rows.LastOrDefault()?.Forces ?? previousForce;
                    var risk = Estimate238(lab, g, atReview, previousForce, tape.AsSpan(atReview.State.Next), lastOutward);
                    lastOutward = risk.Outward;
                    lastRisk = risk;
                    var requested = Request(atReview, risk, previousForce);
                    queue.Add(new(review, review + ReactionSeconds216, requested));
                    tape = queue.ToArray();
                    review = at.ReviewAnchor + ++slot * Cadence38;
                }
                world.Advance(tape);
            }
            var run = world.Result(plan.Id, at.Seed, tape);
            var f = run.Motion.Flight;
            var score = Observe48(g, run, bend);
            var summary = RecordC236(lab, g, f, at.Seed, bend, 4).Score;
            // Prefix belongs to D-54 even in second-stage recourse. The clock is continuous.
            var result = new RecourseRow238(plan, score, f.Final.State.Time - sources[0].Tape.Seed.State.Time,
                f.Final.Distance, Outward231(f.Final.State, g, lab.Course.Mark(f.Final.State, g).Road.Heading), lastRisk?.Surplus ?? 0,
                summary.Corridor, f.Stop, Hash46(tape.Skip(at.Queue.Length)), f.Steps.Length);
            return (result, at, clock, run);

            Command215 Request(Checkpoint38 s, Lateral238 risk, Forces215? force)
            {
                double dEntry = bend.Entry - s.Distance;
                double engage = Smooth37((plan.LeadMeters + 12 - dEntry) / 20);
                double leanStage = Smooth37((plan.LeadMeters * .46 - dEntry) / 16);
                double exit = Smooth37((s.Distance - bend.NextExit + 18) / 31);
                var warm = At(guide[0], s.Distance).Command;
                var established = At(guide[2], s.Distance).Command;
                double transfer = plan.Blend * engage + (1 - plan.Blend * engage) * Smooth37((s.Distance - d.Final.Distance + 12) / 18);
                double targetDrive = plan.Boost + (plan.TurnDrive - plan.Boost) * leanStage;
                double drive = warm.Bike.Drive + engage * (targetDrive - warm.Bike.Drive) * (1 - exit) + exit * (established.Bike.Drive - warm.Bike.Drive);
                var rider = warm.Target + (established.Target - warm.Target) * transfer +
                    new Vec215(plan.Forward, plan.Lateral, plan.Vertical) * engage * (1 - exit);
                double steer = warm.Bike.SteeringRadians + transfer * (established.Bike.SteeringRadians - warm.Bike.SteeringRadians) +
                    engage * (plan.CounterSteer * (1 - leanStage) + plan.BuildSteer * leanStage) * (1 - exit);
                if (plan.Predictive && risk.Surplus < 1.25 && risk.Outward > .20)
                {
                    // A lateral-only recourse. Roll rate and existing front force influence
                    // timing and magnitude. The paired request keeps identical Drive.
                    double strength = Smooth37((1.25 - risk.Surplus) / 3);
                    double frontLoad = force?.Front.Normal ?? g.Base.Mass * Gravity216 * .45;
                    double frontShare = Math.Clamp(frontLoad / (g.Base.Mass * Gravity216 * .55), .20, 1);
                    double desired = Math.Clamp(.033 * risk.Outward + .12 * risk.YawError + .085 * risk.Roll,
                        -.12, .13) * frontShare;
                    steer += strength * (desired - .036 * RollRate36(s.State, g.Motion(s.State).BodyRate));
                    rider += new Vec215(.075, -.105, -.038) * strength;
                }
                return Command238(steer, drive, rider, warm.LeftFoot + engage * (plan.Foot - warm.LeftFoot) * (1 - exit));
            }
        }

        static State215 At(Flight38 flight, double station)
        {
            int i = Array.BinarySearch(flight.Distances, station);
            return flight.Steps[Math.Clamp(i < 0 ? ~i : i, 0, flight.Steps.Length - 1)].After;
        }
    }

    private static Lateral238 Estimate238(Lab38 lab, Geometry215 g, Checkpoint38 root, Forces215? f,
        ReadOnlySpan<Activation215> pending, double? previousOutward)
    {
        var s = root.State;
        var road = lab.Course.Mark(s, g).Road;
        var v = s.Momentum / g.Base.Mass;
        var outward = new Vec215(Math.Sin(road.Heading), -Math.Cos(road.Heading), 0);
        double vo = v.Dot(outward);
        double outwardAccel = previousOutward is { } past ? (vo - past) / Cadence38 :
            f is { } prior ? (prior.GroundForce + prior.Drag).Dot(outward) / g.Base.Mass : 0;
        double delta = 0;
        foreach (var activation in pending)
            if (activation.Time <= s.Time + ReactionSeconds216 + 1e-10)
                delta += (activation.Command.Bike.SteeringRadians - s.Steer) *
                    Math.Clamp(1 - (activation.Time - s.Time) / ReactionSeconds216, 0, 1);
        double t = ReactionSeconds216;
        double yaw = Difference38(road.Heading, s.Pose.Yaw);
        double tyreNormal = f is { } force ? force.Front.Normal + force.Rear.Normal : g.Base.Mass * Gravity216;
        double occupied = f is { } loads ? Math.Abs(loads.Front.Longitudinal) + Math.Abs(loads.Rear.Longitudinal) : 0;
        double budget = f is { } tyres ? tyres.Front.Capacity + tyres.Rear.Capacity : Grip236(g.Base.Mass) * tyreNormal;
        double inward = Math.Sqrt(Math.Max(0, budget * budget - occupied * occupied)) / g.Base.Mass * Math.Max(0, Math.Cos(yaw));
        double rollRate = RollRate36(s, g.Motion(s).BodyRate);
        double build = Math.Clamp((Math.Max(0, s.Pose.Roll + t * rollRate) + Math.Max(0, yaw)) /
            Steering217.SteeringRateRadiansPerSecond, 0, .35);
        double delayedA = outwardAccel - Math.Clamp(delta, -.12, .12) * inward;
        double reaction = Math.Max(0, vo * (t + build) + .5 * delayedA * Math.Pow(t + build, 2));
        double reverse = Math.Max(0, vo + delayedA * (t + build));
        double braking = reverse * reverse / (2 * Math.Max(.25, inward));
        double uncertainty = .06 + .50 * (Math.Abs(rollRate) + Math.Abs(g.Motion(s).WorldRate.Z)) * t;
        double margin = Outer231(lab, g, s) - SpatialBike36.RequiredSweptMeters;
        return new(margin, vo, outwardAccel, reaction, inward, braking, uncertainty, margin - reaction - braking - uncertainty,
            delta, s.Pose.Roll, yaw, build);
    }

    private static object[] Track238(Lab38 lab, Geometry215 g, SourceMotion236 source, double from)
    {
        var f = source.Replay.Motion.Flight;
        double? prior = null;
        return Reviews48(source.Replay, source.Tape.Clock).Where(i => f.Distances[i] >= from).Select(i =>
        {
            var at = AtReview48(source.Replay, source.Tape.Clock, i);
            var risk = Estimate238(lab, g, at.Seed, at.Last, at.Queue.AsSpan(at.Seed.State.Next), prior);
            prior = risk.Outward;
            double end = at.Seed.State.Time + ReactionSeconds216;
            var irrevocable = f.Steps.Skip(i + 1).TakeWhile(r => r.After.Time < end + 1e-10).ToArray();
            double? observed = irrevocable.Length == 0 ? null : irrevocable.Min(r => Outer231(lab, g, r.After)) - SpatialBike36.RequiredSweptMeters;
            bool refused = source.Replay.Rejected is { Reason: "swept boundary clearance", Candidate: { } rejected } && rejected.Time < end - 1e-10;
            return (object)new { at.Seed, at.Last, Pending = at.Queue.Skip(at.Seed.State.Next), Risk = risk,
                ObservedMinStaticMarginDuringReaction = observed, RefusedBeforeActivation = refused,
                CanonicalStop = f.Stop };
        }).ToArray();
    }
}
