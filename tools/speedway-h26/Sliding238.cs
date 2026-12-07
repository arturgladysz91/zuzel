using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Knots238(string Id, double Drive, double Lead, double FirstSteer, double SecondSteer,
        Vec215 FirstRider, Vec215 SecondRider, double Foot, bool Warm, string? Parent = null, double? ReplanAt = null);
    private sealed record SlideRow238(string Root, Knots238 Plan, double Accepted, string Stop, double Sweep, double Ground,
        double TerminalKph, double LateralTurn, double SlipSeconds, double SlideSeconds, double InwardAverage,
        double PeakDeceleration, double TotalDecelerationImpulse, double MaximumRoll, double MinimumFront, double MinimumRear,
        double BootImpulse, EnergyR236 Work, double[] AcceptedHorizons, double[] QualifiedSlideHorizons, string Digest);

    private static void Sliding238(Lab38 lab, string output, ReducedPlant236.Variant237 selected)
    {
        var g = Carrier234(lab);
        var model = Plant238(lab, g, selected with { SharedGeometry = true, Diagnostics238 = true });
        var receipts = new List<SlideRow238>();
        foreach (var id in new[] { "established-powered-slide", "slide-initiation", "held-curve", "held-boot-load" })
        {
            var input = Case238(lab, id);
            var start = Start238(input);
            var initial = model.Map(g, start.Seed.State, input.Last);
            var warm = input.Tape.Tape;
            double until = initial.Time + Horizons238[^1];
            var plans = Enumerable.Range(0, 60).Select(i =>
            {
                double U(int radix) => Radical47(i + 1, radix);
                return new Knots238($"S{i:00}", new[] { .35, .76, 1 }[i % 3], .16 + .57 * U(2),
                    .11 * (2 * U(3) - 1), .15 * (2 * U(5) - 1),
                    new(.11 * U(7), .16 * (U(11) - .68), -.10 * U(13)),
                    new(.13 * (U(17) - .23), .20 * (U(19) - .60), -.09 * U(23)), U(29), i % 2 == 0);
            }).ToArray();
            var firstStage = plans.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(plan =>
            {
                var queue = Make238(start, warm, until, plan);
                var run = RunReduced236(lab, model, initial, start.Seed.Distance, queue, .010, until, null);
                return (Row: SlideMeasure238(id, plan, run, until - initial.Time, g.Base.Mass), Run: run, Queue: queue);
            }).ToArray();
            int switchSlot = 9;
            double replan = initial.Time + switchSlot * Cadence38;
            var parents = firstStage.Where(x => x.Row.Accepted >= replan - initial.Time + .12)
                .GroupBy(x => x.Row.Plan.Drive).Select(group => group.OrderByDescending(x => x.Row.SlideSeconds)
                    .ThenByDescending(x => x.Row.Accepted).First()).ToArray();
            var late = parents.SelectMany(parent => Enumerable.Range(0, 8).Select(i => (Parent: parent, Attempt: i)))
                .AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(task =>
                {
                    var parent = task.Parent;
                    int i = task.Attempt;
                    var old = parent.Row.Plan;
                    var plan = old with { Id = $"{old.Id}-R{i}", Parent = old.Id, ReplanAt = replan,
                        SecondSteer = old.SecondSteer + .12 * (Radical47(i + 1, 2) - .5),
                        SecondRider = old.SecondRider + new Vec215(.14 * (Radical47(i + 1, 3) - .5),
                            .14 * (Radical47(i + 1, 5) - .5), .09 * (Radical47(i + 1, 7) - .5)),
                        Foot = Radical47(i + 1, 11) };
                    var next = Make238(start, warm, until, plan);
                    var queue = parent.Queue.TakeWhile(q => q.Requested < replan - 1e-10)
                        .Concat(next.Where(q => q.Requested >= replan - 1e-10)).ToArray();
                    var run = RunReduced236(lab, model, initial, start.Seed.Distance, queue, .010, until, null);
                    double activation = replan + ReactionSeconds216;
                    if (!run.Motion.Where(x => x.Time <= activation + 1e-9)
                            .SequenceEqual(parent.Run.Motion.Where(x => x.Time <= activation + 1e-9)))
                        throw new InvalidDataException("Slide recourse altered its irrevocable prefix.");
                    return (Row: SlideMeasure238(id, plan, run, until - initial.Time, g.Base.Mass), Run: run, Queue: queue);
                }).ToArray();
            var evaluated = firstStage.Concat(late).ToArray();
            receipts.AddRange(evaluated.Select(x => x.Row));
            var top = evaluated.GroupBy(x => x.Row.Plan.Drive).SelectMany(group => group
                .OrderByDescending(x => x.Row.SlideSeconds).ThenByDescending(x => x.Row.Accepted).Take(2))
                .Concat(evaluated.OrderByDescending(x => x.Row.PeakDeceleration).Take(2)).DistinctBy(x => x.Row.Plan.Id).ToArray();
            var archived = top.Select(x =>
            {
                var proof = Meshes238.Select(mesh =>
                {
                    var run = mesh == .010 ? x.Run : RunReduced236(lab, model, initial, start.Seed.Distance, x.Queue, mesh, until, null);
                    CheckReduced238(lab, model, run, start.Seed.Distance, mesh, until, null);
                    return new { Mesh = mesh, Row = SlideMeasure238(id, x.Row.Plan, run, until - initial.Time, g.Base.Mass),
                        Commands = run.Commands, run.Motion, run.End, CommandOnly = true };
                }).ToArray();
                return new { x.Row.Plan, Meshes = proof };
            }).ToArray();
            var soil = new[] { 0d, .06, .12 }.Select(coefficient =>
            {
                var r = Plant238(lab, g, selected with { SharedGeometry = true, Diagnostics238 = true }, coefficient);
                var state = r.Map(g, start.Seed.State, input.Last);
                var rrun = RunReduced236(lab, r, state, start.Seed.Distance, warm, .01, initial.Time + input.Seconds, null);
                CheckReduced238(lab, r, rrun, start.Seed.Distance, .01, initial.Time + input.Seconds, null);
                var c = Carrier234(lab, soil: coefficient);
                var comparison = Shoot236(lab, c, start, input.Tape.Clock, id, warm);
                var path = comparison.Motion.Flight;
                var tape = Capture229(lab, c, id, input.Tape.Clock, comparison);
                var replay = Replay48(lab, c, tape);
                var receipt = Digest46(lab, c, input.Tape.Clock, replay);
                double accepted = Math.Min(rrun.End.Time, path.Final.State.Time);
                return new { Coefficient = coefficient, CommonSeconds = accepted - initial.Time,
                    Reduced = new { rrun.Digest, rrun.Stop, rrun.Energy, rrun.MinimumBoundary, rrun.MinimumGround, rrun.Motion },
                    Exact = new { path.Stop, Tape = tape, Replay = receipt, Measure = CSlideForces238(path, c, accepted) } };
            }).ToArray();
            Save(Path.Combine(output, id + ".json.gz"), new { Id = id, Variant = selected, Root = start.Seed,
                Pending = start.Queue.Skip(start.Seed.State.Next), Trials = evaluated.Select(x => x.Row),
                UniqueCommands = evaluated.Select(x => Hash46(x.Queue.Skip(start.Queue.Length))).Distinct().Count(),
                Archived = archived, Soil = soil }, true);
            Console.WriteLine($"{id}: {evaluated.Length} requests, max slide evidence {evaluated.Max(x => x.Row.SlideSeconds):F3}s");
        }
        Save(Path.Combine(output, "sliding-summary.json"), new { Variant = selected.Id, Rows = receipts });
    }

    private static Activation215[] Make238(Start47 start, Activation215[] warm, double until, Knots238 plan)
    {
        var commands = new List<Activation215>(start.Queue);
        double begin = start.Seed.State.Time;
        int cursor = Math.Max(0, Array.FindLastIndex(warm, r => r.Requested <= begin + 1e-9));
        for (int i = 0; begin + i * Cadence38 <= until + 1e-9; i++)
        {
            double now = begin + i * Cadence38;
            while (cursor + 1 < warm.Length && warm[cursor + 1].Requested <= now + 1e-9) cursor++;
            var old = plan.Warm && warm.Length != 0 ? warm[cursor].Command : start.Seed.State.Command;
            double phase = Smooth37((now - begin) / plan.Lead);
            var rider = (plan.Warm ? old.Target : default) + plan.FirstRider * (1 - phase) + plan.SecondRider * phase;
            double steer = (plan.Warm ? old.Bike.SteeringRadians : .25 * old.Bike.SteeringRadians) +
                plan.FirstSteer * (1 - phase) + plan.SecondSteer * phase;
            var command = Command238(steer, plan.Drive, rider, plan.Foot);
            commands.Add(new(now, now + ReactionSeconds216, command));
        }
        return commands.ToArray();
    }

    private static Command215 Command238(double steer, double drive, Vec215 rider, double foot) =>
        new(new((float)Math.Clamp(steer, -Steering217.MaximumSteeringRadians, Steering217.MaximumSteeringRadians),
            (float)Math.Clamp(drive, 0, 1)), new(Math.Clamp(rider.X, -.22, .22), Math.Clamp(rider.Y, -.20, .20),
            Math.Clamp(rider.Z, -.18, .18))) { LeftFoot = Math.Clamp(foot, 0, 1) };

    private static SlideRow238 SlideMeasure238(string id, Knots238 plan, ReducedRun236 run, double horizon, double mass)
    {
        var rows = run.Motion;
        double time = run.End.Time - run.Initial.Time;
        double Inward(Motion236 x) => x.Curvature * Math.Pow(x.Kph / 3.6, 2);
        double Sideslip(Motion236 x) => Difference38(x.Direction, x.Heading);
        // Sampled diagnostic of a powered, inward, visibly slipping trajectory.
        // The separate continuous geometry and full-horizon gates stay authoritative.
        bool IsSlide(Motion236 x) => x.Drive >= .30 && Math.Abs(Sideslip(x)) >= .07 && Inward(x) >= .5;
        double SlideTime(IEnumerable<Motion236> trace) => trace.Where(IsSlide).Sum(x => x.Step);
        double turn = rows.Zip(rows.Skip(1), (a, b) => Difference38(b.Direction, a.Direction)).Sum();
        double initialOutward = rows.Length > 0 ? rows[0].Outward : 0;
        var accepted = Horizons238.Where(s => s <= time + 1e-8 && s <= horizon).ToArray();
        return new(id, plan, time, run.Stop, run.MinimumBoundary, run.MinimumGround, run.End.Velocity.Norm * 3.6,
            turn, rows.Where(x => Math.Abs(Sideslip(x)) >= .07).Sum(x => x.Step), SlideTime(rows),
            rows.Sum(x => x.Step * Inward(x)) / Math.Max(1e-8, time), rows.Select(x => Math.Max(0, -x.Along * mass)).DefaultIfEmpty().Max(),
            rows.Sum(x => Math.Max(0, -x.Along * mass) * x.Step), rows.Select(x => Math.Abs(x.Roll)).DefaultIfEmpty().Max(),
            rows.Select(x => x.FrontNormal).DefaultIfEmpty().Min(), rows.Select(x => x.RearNormal).DefaultIfEmpty().Min(),
            rows.Sum(x => x.BootNormal * x.Step), run.Energy, accepted,
            accepted.Where(s => SlideTime(rows.Where(x => x.Time <= run.Initial.Time + s + 1e-9)) >= .70 * s &&
                Math.Abs(rows.Last(x => x.Time <= run.Initial.Time + s + 1e-9).Outward) <= Math.Max(2, Math.Abs(initialOutward))).ToArray(),
            run.Digest);
    }

    private static object CSlideForces238(Flight38 flight, Geometry215 g, double commonUntil)
    {
        var rows = flight.Steps.Where(r => r.After.Time <= commonUntil + 1e-9).Select(r =>
        {
            var momentum = r.Midpoint.Momentum / g.Base.Mass;
            var forward = new Vec215(momentum.X, momentum.Y, 0);
            var speed = forward.Norm;
            var f = r.Forces;
            return new { r.After.Time, r.Plan.Duration, r.Before.Command.Bike.Drive,
                Kph = speed * 3.6, NetTangential = (f.GroundForce + f.Drag).Dot(forward) / Math.Max(1e-9, speed),
                CInward = Inward229(g, r), f.EnginePower, Pumping = f.EngineLoss, Clutch = f.TransmissionLoss,
                Bearings = f.BearingLoss, f.SlideLoss, f.SoilLossWatts, f.SoilResistanceNewtons,
                AerodynamicAndRolling = -f.Drag.Dot(forward), Boot = f.LeftFoot?.Contact.Dissipation ?? 0,
                WheelKinetic = .5 * r.After.Wheel * r.After.Wheel / g.Base.WheelInertia,
                EngineKinetic = .5 * r.After.Crank * r.After.Crank / g.Base.CrankInertia };
        }).ToArray();
        return new { Rows = rows, PeakNetTangentialDeceleration = rows.Select(x => Math.Max(0, -x.NetTangential)).DefaultIfEmpty().Max() };
    }
}
