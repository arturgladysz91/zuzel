using System.Globalization;
using System.Text.Json;
using SharedWorldSpeedway;
using StateR = SpeedwayHandling.ReducedPlant236.State;
using ForceR = SpeedwayHandling.ReducedPlant236.Force;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Tune239(string Id, double CornerKph, double StraightKph, double Line, double LeadMeters,
        double RollGain, double Damping, double SteeringHorizon, double LeanScale, double Posture, double Foot,
        double? FixedDrive = null, double? FixAfterStation = null);
    private sealed record Receipt239(ReducedPlant236.Variant237 Variant, string Root, Checkpoint38 Source, StateR Initial,
        double Station, double? Anchor, double Mesh, double Until, double? Finish, Activation215[] Commands,
        string Digest, string Stop, double EndStation, double Boundary, double Ground);

    private sealed record HandlingRow239(string Id, double Mesh, double Seconds, string Stop, string Digest,
        double RollError, double RollIntegralRadSeconds, double PitchError, double YawError, double SpeedError,
        double FrontError, double RearError, ForceR InitialProbe, ForceR? LastSupport, GroundFailure239? Failure, object[] Early, Motion236[] Motion,
        double MinimumBoundary, double MinimumGround, StateR Initial, StateR End, EnergyR236 Energy, bool CommandOnly);
    private static void Handling239(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        string[] ids = ["positive-steer-pair", "negative-countersteer", "standing-full-launch",
            "established-powered-slide", "held-curve", "held-boot-load", "held-exit"];
        foreach (var id in ids)
        {
            var input = Case238(lab, id);
            var baseline = Replay238(lab, g, input);
            var exact = baseline.Motion.Flight;
            var at = Start238(input);
            var measurements = (from variant in Plants239
                                from mesh in Meshes238
                                select Compare(variant, mesh)).ToArray();
            var trace = exact.Steps.Select((r, i) => new { r.After.Time, r.After.Pose.Roll, r.After.Pose.Pitch,
                r.After.Pose.Yaw, Station = exact.Distances[i], Speed = r.After.Momentum.Plane.Norm / g.Base.Mass,
                FrontGap = r.Forces.Front.Patch.Gap, RearGap = r.Forces.Rear.Patch.Gap, FrontN = r.Forces.Front.Normal,
                RearN = r.Forces.Rear.Normal, BootN = r.Forces.LeftFoot?.Force.Z ?? 0,
                r.After.Center.Z, VerticalSpeed = r.After.Momentum.Z / g.Base.Mass, r.After.Command.Bike.Drive });
            Save(Path.Combine(output, $"handling-{id}.json.gz"), new { Id = id, Exact = Digest46(lab, g, input.Tape.Clock, baseline),
                Source = input.Tape, ExactTrace = trace, Variants = measurements }, true);
            Console.WriteLine($"{id}: {string.Join(", ", measurements.Where(x => x.Mesh == .01).Select(x => $"{x.Id} {x.Seconds:F2}s/{x.RollError:F1}deg"))}");

            object[] Early(ReducedRun236 run) =>
                new[] { .02, .05, .10, .20, .50, .75, 1.0, 1.8 }.Select(seconds =>
                {
                    var r = run.Motion.LastOrDefault(x => x.Time <= run.Initial.Time + seconds + 1e-8);
                    return (object)new { Seconds = seconds, Sample = r };
                }).ToArray();

            HandlingRow239 Compare(ReducedPlant236.Variant237 v, double mesh)
            {
                var model = Plant238(lab, g, v);
                var state = model.Map(g, at.Seed.State, input.Last);
                double until = state.Time + input.Seconds;
                GroundFailure239? failure = null;
                var run = RunReduced236(lab, model, state, at.Seed.Distance, input.Tape.Tape, mesh, until, null,
                    rejected: r => failure = Failure239(model, r), posture239: true);
                CheckReduced238(lab, model, run, at.Seed.Distance, mesh, until, null);
                int index = 0;
                var differences = new List<(double Step, double Roll, double Pitch, double Yaw, double Speed, double Front, double Rear)>();
                foreach (var r in run.Motion.Where(x => x.Time <= exact.Final.State.Time + 1e-9))
                {
                    while (index + 1 < exact.Steps.Length && exact.Steps[index].After.Time < r.Time - 1e-10) index++;
                    var c = exact.Steps[index];
                    double w = Math.Clamp((r.Time - c.Before.Time) / (c.After.Time - c.Before.Time), 0, 1);
                    double At(double a, double b) => a + w * Difference38(b, a);
                    differences.Add((r.Step, Math.Abs(Difference38(r.Roll, At(c.Before.Pose.Roll, c.After.Pose.Roll))),
                        Math.Abs(Difference38(At(c.Before.Pose.Pitch, c.After.Pose.Pitch), (r.Attitude239?.Pitch ?? state.Pitch))),
                        Math.Abs(Difference38(r.Heading, At(c.Before.Pose.Yaw, c.After.Pose.Yaw))),
                        Math.Abs(r.Kph - (c.Before.Momentum.Plane * (1 - w) + c.After.Momentum.Plane * w).Norm / g.Base.Mass * 3.6),
                        Math.Abs(c.Forces.Front.Normal - r.FrontNormal), Math.Abs(c.Forces.Rear.Normal - r.RearNormal)));
                }
                return new(v.Id, mesh, run.End.Time - state.Time, run.Stop, run.Digest,
                    differences.Select(x => x.Roll * 180 / Math.PI).DefaultIfEmpty().Max(),
                    differences.Sum(x => x.Roll * x.Step),
                    differences.Select(x => x.Pitch * 180 / Math.PI).DefaultIfEmpty().Max(),
                    differences.Select(x => x.Yaw * 180 / Math.PI).DefaultIfEmpty().Max(),
                    differences.Select(x => x.Speed).DefaultIfEmpty().Max(),
                    differences.Select(x => x.Front).DefaultIfEmpty().Max(), differences.Select(x => x.Rear).DefaultIfEmpty().Max(),
                    model.Probe238(state), run.FinalForces, failure, Early(run), run.Motion,
                    run.MinimumBoundary, run.MinimumGround, run.Initial, run.End, run.Energy, true);
            }
        }
    }

    private static void Bend239(Lab38 lab, string output, string[] arguments)
    {
        var g = Carrier234(lab);
        var standing = Case238(lab, "standing-full-launch");
        var launch = Start238(standing);
        var source = Nominal236(lab);
        var matched = Matched236(lab);
        var rolling = ReviewAt236(source, matched.Tape.Seed);
        var roots = new[] { (Id: "standing", Start: launch), (Id: "rolling-C", Start: rolling) };
        string rootName = arguments.ElementAtOrDefault(0) ?? "standing";
        var root = roots.Single(x => x.Id == rootName);
        string? onlyVariant = arguments.ElementAtOrDefault(1);
        int requested = arguments.ElementAtOrDefault(2) is { } count ? int.Parse(count, CultureInfo.InvariantCulture) : 14;
        var first = PhysicalBend239(root.Start.Seed);
        Console.WriteLine(FormattableString.Invariant($"Physical markers {first.Start:F2} / {first.Entry:F2} / {first.NextExit:F2} / {first.Finish:F2}"));
        foreach (var variant in Plants239.Where(x => onlyVariant is null || x.Id == onlyVariant))
        {
            var sporting = variant with { GroundSweep239 = true };
            var model = Plant238(lab, g, sporting);
            var initial = model.Map(g, root.Start.Seed.State, root.Start.Last);
            double until = initial.Time + 33;
            double finish = first.Finish;
            var defaultTune = new Tune239("T00", 55, 62, .51, 14, 34, 10, .11, 1.08, .045, 0);
            var tunes = Enumerable.Range(0, requested).Select(i =>
            {
                double U(int radix) => Radical47(i + 1, radix);
                return i == 0 ? defaultTune : new Tune239($"T{i:00}", 44 + 24 * U(2), 54 + 27 * U(3),
                    .40 + .25 * U(5), 10 + 16 * U(7), 23 + 43 * U(11), 7 + 7 * U(13),
                    .065 + .10 * U(17), .84 + .49 * U(19), .015 + .085 * U(23), i % 3 == 0 ? .50 * U(29) : 0);
            }).ToArray();
            var tested = tunes.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(tune => Test(tune, .01, until, finish)).ToArray();
            var ranked = tested.OrderByDescending(x => x.Run.Station >= finish).ThenBy(x => x.Run.Station >= finish ?
                x.Run.End.Time : -x.Run.Station).ToArray();
            var leader = ranked[0];
            var controls = new[] { .28, .48, .72, 1d }.Select(d =>
                Test(leader.Tune with { Id = FormattableString.Invariant($"fixed-{d:F2}"), FixedDrive = d }, .01, until, finish))
                .Concat(new[] { .28, .48, .72, 1d }.Select(d => Test(leader.Tune with {
                    Id = FormattableString.Invariant($"matched-fixed-{d:F2}"), FixedDrive = d,
                    FixAfterStation = first.Entry - 9 }, .01, until, finish))).ToArray();
            foreach (var x in ranked.Take(3).Concat(controls))
                Archive(x, .01, until, finish);

            if (leader.Run.Station >= finish)
            {
                var endLap = first.Start + Frame.LapMeters;
                foreach (double mesh in Meshes238)
                    Archive(Test(leader.Tune with { Id = FormattableString.Invariant($"continue-{mesh:F3}") }, mesh, initial.Time + 65, endLap),
                        mesh, initial.Time + 65, endLap);
                foreach (double mesh in new[] { .005, .020 })
                    Archive(Test(leader.Tune with { Id = FormattableString.Invariant($"mesh-{mesh:F3}") }, mesh, until, finish), mesh, until, finish);
            }
            Save(Path.Combine(output, $"bend-{rootName}-{variant.Id}.json"), new { Variant = variant, Root = rootName, Window = first,
                Initial = initial, Rows = ranked.Concat(controls).Select(x => new { x.Tune, x.Run.Stop, x.Run.Station,
                    x.Run.End.Time, x.Run.MinimumBoundary, x.Run.MinimumGround, x.Failure, x.Score, x.Run.Digest,
                    Requests = x.Run.Commands.Length, CommandDigest = Hash46(x.Run.Commands) }).ToArray() });
            Console.WriteLine($"{rootName}/{variant.Id}: {ranked.Count(x => x.Run.Station >= finish)} complete / {requested}, " +
                $"furthest {leader.Run.Station:F2}/{finish:F2} ({leader.Run.Stop})");

            (Tune239 Tune, ReducedRun236 Run, GroundFailure239? Failure, Summary236 Score) Test(Tune239 tune,
                double mesh, double endClock, double destination)
            {
                GroundFailure239? failure = null;
                var run = RunReduced236(lab, model, initial, root.Start.Seed.Distance, root.Start.Queue, mesh, endClock,
                    destination, root.Start.ReviewAnchor, (s, station, road, f) =>
                        Command239(model, tune, s, station, road, f, root.Start.Queue),
                    r => failure = Failure239(model, r), posture239: true);
                var score = Summarize236(run.Motion, initial.Time, root.Start.Seed.Distance, initial.XY,
                    run.MinimumBoundary, run.MinimumGround, run.Stop, first, 5).Score;
                return (tune, run, failure, score);
            }

            void Archive((Tune239 Tune, ReducedRun236 Run, GroundFailure239? Failure, Summary236 Score) x,
                double mesh, double endClock, double destination)
            {
                var run = x.Run;
                CheckReduced238(lab, model, run, root.Start.Seed.Distance, mesh, endClock, destination, root.Start.ReviewAnchor);
                var receipt = new Receipt239(sporting, rootName, root.Start.Seed, initial, root.Start.Seed.Distance,
                    root.Start.ReviewAnchor, mesh, endClock, destination, run.Commands, run.Digest, run.Stop, run.Station,
                    run.MinimumBoundary, run.MinimumGround);
                var windows = new[] { first, Shift231(first, 1) with { Start = first.Finish } }.Select(w => Summarize236(run.Motion, initial.Time,
                    root.Start.Seed.Distance, initial.XY, run.MinimumBoundary, run.MinimumGround, run.Stop, w, 5).Score);
                Save(Path.Combine(output, $"{rootName}-{variant.Id}-{x.Tune.Id}.json.gz"), new { x.Tune, Receipt = receipt,
                    x.Score, Windows = windows, x.Failure, run.End, run.Energy, run.Motion, Pending = root.Start.Queue.Skip(initial.Next),
                    CommandOnly = true }, true);
            }
        }
        if (onlyVariant is not null && Plants239.All(x => x.Id != onlyVariant)) throw new ArgumentException("Unrecognized variant.");
    }

    private static void Progress239(Lab38 lab, string output, string benchmark)
    {
        var doc = Read199<JsonElement>(benchmark);
        var chosen = doc.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
        var tune = doc.GetProperty("Tune").Deserialize<Tune239>(Json)!;
        var model = Plant238(lab, Carrier234(lab), chosen.Variant);
        var first = PhysicalBend239(chosen.Source);
        var prefix = doc.GetProperty("Pending").Deserialize<Activation215[]>(Json)!;
        var queue = chosen.Commands.Take(chosen.Initial.Next).Concat(prefix).ToArray();
        foreach (var mesh in Meshes238)
        {
            double destination = Math.Max(chosen.Station + 4 * Frame.LapMeters, Shift231(first, 7).Finish);
            double until = chosen.Initial.Time + 155;
            GroundFailure239? failure = null;
            var run = RunReduced236(lab, model, chosen.Initial, chosen.Station, queue, mesh, until, destination, chosen.Anchor!.Value,
                (s, station, road, f) => Command239(model, tune, s, station, road, f, queue),
                r => failure = Failure239(model, r), posture239: true);
            CheckReduced238(lab, model, run, chosen.Station, mesh, until, destination, chosen.Anchor);
            var windows = Enumerable.Range(0, 8).Select(i =>
            {
                var current = Shift231(first, i);
                return current with { Start = i == 0 ? first.Start : Shift231(first, i - 1).Finish };
            }).Select(w => new { Window = w, Score = Summarize236(run.Motion, run.Initial.Time, chosen.Station,
                run.Initial.XY, run.MinimumBoundary, run.MinimumGround, run.Stop, w, 5).Score }).ToArray();
            var receipt = chosen with { Mesh = mesh, Until = until, Finish = destination, Commands = run.Commands, Digest = run.Digest,
                Stop = run.Stop, EndStation = run.Station, Boundary = run.MinimumBoundary, Ground = run.MinimumGround };
            double? TimeAt(double station)
            {
                int i = Array.FindIndex(run.Motion, x => x.Station >= station);
                if (i <= 0) return null;
                var before = run.Motion[i - 1];
                var after = run.Motion[i];
                return before.Time - run.Initial.Time + (after.Time - before.Time) *
                    (station - before.Station) / (after.Station - before.Station);
            }
            var lapTimes = Enumerable.Range(1, 4).Select(i => TimeAt(chosen.Station + i * Frame.LapMeters)).ToArray();
            string path = FormattableString.Invariant($"progress-{chosen.Root}-{chosen.Variant.Id}-{mesh:F3}.json.gz");
            Save(Path.Combine(output, path), new { Tune = tune, Receipt = receipt, Windows = windows, LapTimes = lapTimes,
                Failure = failure, run.End, run.Energy, run.Motion, Pending = prefix, CommandOnly = true }, true);
            Console.WriteLine(FormattableString.Invariant($"{chosen.Root} {mesh:F3}: {run.Stop} at {run.Station:F2}/{destination:F2}; {lapTimes.Count(x => x.HasValue)} circuits, {windows.Count(x => x.Score.Time.HasValue)} bend recoveries"));
        }
    }

    private static Window48 PhysicalBend239(Checkpoint38 source)
    {
        var initial = Frame.Project(new((float)source.State.Center.X, (float)source.State.Center.Y));
        var upcoming = Frame.Track.CornerTopology.Corners.Select(c =>
        {
            double entry = Frame.SegmentStartMeters(c.StartSegmentIndex);
            double forward = (entry - initial.ReferenceMeters + Frame.LapMeters) % Frame.LapMeters;
            return (Entry: source.Distance + forward, Length: Frame.SegmentStartMeters(c.StartSegmentIndex + c.SegmentCount) - entry);
        }).OrderBy(x => x.Entry).First();
        double exit = upcoming.Entry + upcoming.Length;
        return new(source.Distance, source.Distance, upcoming.Entry, upcoming.Entry + upcoming.Length * .5, exit, exit + 22);
    }

    private static void Replay239(Lab38 lab, string archive)
    {
        var row = Read199<JsonElement>(archive).GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
        var model = Plant238(lab, Carrier234(lab), row.Variant);
        var run = RunReduced236(lab, model, row.Initial, row.Station, row.Commands, row.Mesh, row.Until, row.Finish, row.Anchor);
        if (run.Digest != row.Digest || run.Stop != row.Stop || run.Station != row.EndStation ||
            run.MinimumBoundary != row.Boundary || run.MinimumGround != row.Ground)
            throw new InvalidDataException("Archived reduced command replay failed.");
        Console.WriteLine($"{row.Root} {row.Variant.Id} {row.Mesh:F3}: {row.Digest} {row.Stop}");
    }

    private static Command215 Command239(ReducedPlant236 plant, Tune239 t, StateR s, double station,
        RoadPoint road, ForceR? previous, Activation215[] pending, double inwardLimit = 6.5,
        Action<double, double, double>? observed = null)
    {
        double speed = s.Velocity.Norm;
        var physical = Frame.PhysicalPosition(road);
        double lateral = physical.InnerMeters - physical.WidthMeters * t.Line;
        double direction = speed > .6 ? Math.Atan2(s.Velocity.Y, s.Velocity.X) : s.Yaw;
        double look = Math.Max(7, t.LeadMeters + .30 * (speed - 16));
        double headingError = Difference38(road.Heading, direction);
        double RoadCurve(double at, double span) =>
            Difference38(Frame.RoadAt(at + span, road.OffsetMeters).Heading,
                Frame.RoadAt(at - span, road.OffsetMeters).Heading) / (2 * span);
        double curvature = RoadCurve(road.ReferenceMeters + .26 * look, .48 * look);
        double previewK = Enumerable.Range(0, 5).Max(i => Math.Abs(RoadCurve(road.ReferenceMeters + i * look * .47, 5)));
        double corner = Smooth37((previewK - .0015) / .017);
        if (t.FixAfterStation is { } start && station < start) t = t with { FixedDrive = null };
        double speedTarget = (t.StraightKph + (t.CornerKph - t.StraightKph) * corner) / 3.6;
        double steerCurve = curvature + 1.8 * headingError / look + 2.2 * lateral / (look * look);
        double desiredAy = Math.Clamp(speed * speed * steerCurve, -4.4, inwardLimit);
        observed?.Invoke(speed * speed * steerCurve, desiredAy, -t.LeanScale * Math.Atan2(desiredAy, Gravity216) +
            .75 * t.Posture * Math.Tanh(desiredAy / 4));
        return BalanceAction239(plant, t, s, previous, pending, headingError, desiredAy, speedTarget);
    }

    private static Command215 BalanceAction239(ReducedPlant236 plant, Tune239 t, StateR s, ForceR? previous,
        Activation215[] pending, double headingError, double desiredAy, double speedTarget)
    {
        double speed = s.Velocity.Norm;
        var target = new Vec215(.035, t.Posture * Math.Tanh(desiredAy / 4), -.018);
        double lean = -t.LeanScale * Math.Atan2(desiredAy, Gravity216) + .75 * target.Y;
        var delayed = Forecast(s, pending, ReactionSeconds216, out _);
        if (!double.IsFinite(delayed.Roll)) return Command238(s.Active.Bike.SteeringRadians, 0, target, 0);
        double rollGoal = Math.Clamp(t.RollGain * (lean - delayed.Roll) - t.Damping * delayed.RollRate, -22, 22);
        double accelerationGoal = Math.Clamp(1.7 * (speedTarget - delayed.Velocity.Norm), -3.4, 4.1);
        double currentDrive = delayed.Active.Bike.Drive;
        double launchDrive = Math.Min(.70, .44 + .07 * speed);
        double gas = t.FixedDrive ?? (speed < 4 ? launchDrive : Math.Clamp(
            .38 + .20 * accelerationGoal - .05 * (previous?.Tangent ?? 0), 0, 1));
        double foot = t.Foot * Smooth37((Math.Abs(lean) - .22) / .22);

        if (speed < 2)
            return Command238(Math.Clamp(.7 * headingError + 1.1 * delayed.Roll + .27 * delayed.RollRate, -.14, .14),
                gas, target, 0);

        double maxSteerChange = Math.Min(.28, t.SteeringHorizon * Steering217.SteeringRateRadiansPerSecond);
        double lo = Math.Max(-Steering217.MaximumSteeringRadians, delayed.Steer - maxSteerChange);
        double hi = Math.Min(Steering217.MaximumSteeringRadians, delayed.Steer + maxSteerChange);
        var best = Command238(delayed.Steer, gas, target, foot);
        double cost = double.PositiveInfinity;
        foreach (double drive in t.FixedDrive.HasValue ? new[] { gas } : new[] { gas, Math.Max(0, gas - .25), Math.Min(1, gas + .25) })
        {
            double lower = lo, upper = hi;
            for (int i = 0; i < 9; i++)
            {
                double steer = i == 0 ? Math.Clamp(delayed.Steer, lower, upper) : i == 1 ? lo : i == 2 ? hi : .5 * (lower + upper);
                var cmd = Command238(steer, drive, target, foot);
                var r = Forecast(delayed with { Active = cmd }, [], t.SteeringHorizon, out var sample);
                if (!double.IsFinite(r.Roll)) continue;
                double induced = (r.RollRate - delayed.RollRate) / t.SteeringHorizon;
                double remainingGround = plant.Ground239(H36Footprint, r);
                double anticipatedGround = Math.Min(remainingGround, remainingGround + (remainingGround - plant.Ground239(H36Footprint, delayed)) *
                    Cadence38 / t.SteeringHorizon);
                double hazard = Math.Max(0, .035 - anticipatedGround) / .035;
                double achieved = (r.Velocity.Norm - delayed.Velocity.Norm) / t.SteeringHorizon;
                double match = (induced - rollGoal) / 9;
                double speedError = (achieved - accelerationGoal) / 3.2;
                double slip = Math.Max(0, Math.Abs(sample.RearSlip) - .16) / .26;
                double change = (steer - delayed.Steer) / .22;
                double value = match * match + .38 * speedError * speedError + .08 * slip * slip +
                    .07 * change * change + 8 * hazard * hazard;
                if (double.IsFinite(value) && value < cost) (cost, best) = (value, cmd);
                if (i < 3) continue;
                if (induced > rollGoal) upper = steer; else lower = steer;
            }
        }
        return best;

        StateR Forecast(StateR start, Activation215[] queue, double duration, out ForceR last)
        {
            var subject = start;
            last = default;
            double end = start.Time + duration;
            while (subject.Time < end - 1e-10)
            {
                var dt = Math.Min(.018, end - subject.Time);
                ReducedPlant236.Step step;
                try { step = plant.Advance(subject, queue, dt); }
                catch (InvalidOperationException e) when (e.Message == "thin-ring geometry envelope")
                {
                    return subject with { Roll = double.NaN };
                }
                subject = step.After;
                last = step.Forces;
                if (!double.IsFinite(subject.Roll + subject.Velocity.Norm) || Math.Abs(subject.Roll) > 1.15 ||
                    Math.Abs(subject.Pitch) > .65) return subject with { Roll = double.NaN };
            }
            return subject;
        }
    }
}
