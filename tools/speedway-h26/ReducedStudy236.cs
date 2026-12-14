using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Feedback236(double InwardReserve, double Preview, double LineFraction, double LeanGain,
        double RateGain, double MaximumDrive, double LateralResponse, double AccelLead);
    private sealed record Latency240(double P50, double P95, double P99, double Maximum, int Misses, int Decisions);
    private sealed record Cost236(double PlantCpu, double GeometryCpu, double ControllerCpu, double TotalCpu,
        double PlantWall, double GeometryWall, double Wall,
        long Allocated, int Steps, int Sweeps, int Reviews, double P50Ms, double P95Ms, double MaximumMs)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Latency240? Live240 { get; init; }
    }
    private sealed record EnergyR236(double Engine = 0, double Rider = 0, double Tyres = 0, double Soil = 0, double Drag = 0,
        double EngineLoss = 0, double Clutch = 0, double Bearing = 0, double KineticChange = 0)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public double Boot238 { get; init; }
    }
    private sealed record ReducedRun236(ReducedPlant236.State Initial, ReducedPlant236.State End, double Station, string Stop,
        double MinimumBoundary, double MinimumGround, Motion236[] Motion, Activation215[] Commands,
        Cost236 Cost, string Digest, ReducedPlant236.Force? FinalForces, EnergyR236 Energy);
    private sealed record ReducedResult236(string Name, Summary236 Score, Summary236[] Windows, Cost236 Cost,
        bool Exact, string Digest, Feedback236? Feedback, Candidate236? Direct);

    private static void Reduced236(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var seat = NominalSupport216.SeatedReference(g, Gravity216);
        var parameters = new ReducedPlant236.Parameters(Grip236(g.Base.Mass), lab.Fixture.Ratio,
            SteeringRate: Steering217.SteeringRateRadiansPerSecond);
        var model = new ReducedPlant236(g, seat, lab.Fixture.Release, parameters);
        var nominal = Nominal236(lab);
        var matched = Matched236(lab);
        var b = CompleteB236(lab);
        var fast110 = HighSource236(lab, 110);
        var fast120 = HighSource236(lab, 120);
        var first = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = matched.Tape.Seed.Distance };
        var settings = new Feedback236(.65, 20, .58, 15, 5, 1, .95, .16);
        Save(Path.Combine(output, "parameters.json"), new { Parameters = parameters, Baseline = g.Base,
            Rider = Actuator215.Limited, NominalReview = Cadence38, ReactionSeconds216,
            BenchmarkMesh = new[] { .005, .010, .020 }, NominalFeedback = settings });
        Validate236(lab, output, first, seat, parameters, nominal, matched, b, fast110, fast120);

        var root = ReviewAt236(nominal, matched.Tape.Seed);
        var r0 = model.Map(g, root.Seed.State, root.Last);
        double total = root.Seed.State.Time + 28;
        var controlPaths = new List<(ReducedResult236 Result, ReducedRun236 Run)>();
        for (int i = 0; i < 36; i++)
        {
            double U(int radix) => Radical47(i + 1, radix);
            var tune = i == 0 ? settings : new Feedback236(.44 + .34 * U(2), 13 + 19 * U(3), .45 + .23 * U(5),
                6 + 16 * U(7), 2 + 6 * U(11), .63 + .37 * U(13), .61 + .78 * U(17), .10 + .14 * U(19));
            string id = $"R-feedback-{i:00}";
            var run = RunReduced236(lab, model, r0, root.Seed.Distance, root.Queue, .010, total, first.Finish,
                root.ReviewAnchor, (s, station, road, f) => FeedbackAction236(s, station, road, f, tune, g, parameters));
            var summary = Score(id, run, first, tune, null, exact: false);
            controlPaths.Add((summary, run));
        }
        var warm = controlPaths.OrderBy(x => x.Result.Score.Time ?? double.PositiveInfinity)
            .ThenByDescending(x => x.Run.Station).First();
        var baseline = controlPaths[0];
        SaveR(baseline.Result, baseline.Run, root.Queue, first, .010, total);
        if (warm.Result.Name != baseline.Result.Name) SaveR(warm.Result, warm.Run, root.Queue, first, .010, total);
        Save(Path.Combine(output, "feedback.json"), new { Trials = controlPaths.Select(x => x.Result), Selected = warm.Result.Name });
        Console.WriteLine($"R feedback: {controlPaths.Count(x => x.Result.Score.Time is not null)}/36 complete, furthest {warm.Run.Station:F2}");

        var history = warm.Run.Commands.Where(x => x.Requested >= r0.Time - ReviewTolerance46).ToArray();
        var selected = new List<(ReducedResult236 Result, ReducedRun236 Run)>();
        var candidates = Enumerable.Range(0, 60).Select(i =>
        {
            double U(int radix) => Radical47(i + 1, radix);
            double center = i % 4 == 0 && warm.Result.Score.Time is { } time ? time - .9 * U(3)
                : Math.Clamp(warm.Run.End.Time - r0.Time, 1, 18) * U(3);
            return new Candidate236($"R-direct-{i:00}", 0,
                [new Pulse236(center, .25 + 1.2 * U(5), .5 * (U(2) - .35), .070 * (U(7) - .5),
                    new Vec215(U(11) - .4, U(13) - .5, U(17) - .5) * .075, 0)]);
        }).ToArray();
        foreach (var arm in candidates)
        {
            var commands = new List<Activation215>(root.Queue);
            int k = 0;
            long slot = (long)Math.Round((r0.Time - root.ReviewAnchor) / Cadence38);
            for (int i = 0; i * Cadence38 < total - r0.Time; i++)
            {
                double request = root.ReviewAnchor + (slot + i) * Cadence38;
                while (k + 1 < history.Length && history[k + 1].Requested <= request + ReviewTolerance46) k++;
                var c = history.Length == 0 ? r0.Active : history[k].Command;
                commands.Add(new(request, request + ReactionSeconds216, Perturb236(c, request - r0.Time, arm.Pulses, false)));
            }
            var run = RunReduced236(lab, model, r0, root.Seed.Distance, commands.ToArray(), .010, total, first.Finish);
            selected.Add((Score(arm.Id, run, first, null, arm, exact: false), run));
        }
        var distinct = selected.GroupBy(x => Hash46(x.Run.Commands.Skip(root.Queue.Length))).Select(x => x.First()).ToArray();
        var shortlist = distinct.OrderBy(x => x.Result.Score.Time ?? double.PositiveInfinity)
            .ThenByDescending(x => x.Run.Station).Take(3).Concat(distinct.OrderByDescending(x => x.Result.Score.PeakKph).Take(2))
            .DistinctBy(x => x.Result.Name).ToArray();
        foreach (var x in shortlist) SaveR(x.Result, x.Run, root.Queue, first, .010, total);
        Save(Path.Combine(output, "direct.json"), new { Proposals = 60, Unique = distinct.Length, Results = distinct.Select(x => x.Result),
            Archived = shortlist.Select(x => x.Result.Name), Warm = warm.Result.Name });
        Console.WriteLine($"R direct: {distinct.Count(x => x.Result.Score.Time is not null)}/{distinct.Length} complete");

        var two = Shift231(first, 1);
        var four = Shift231(first, 3);
        foreach (var (name, destination, duration) in new[] { ("R-two", two, 32d), ("R-four", four, 54d) })
        {
            var rerun = RunReduced236(lab, model, r0, root.Seed.Distance, root.Queue, .010, r0.Time + duration,
                destination.Finish, root.ReviewAnchor,
                (s, station, road, f) => FeedbackAction236(s, station, road, f, warm.Result.Feedback ?? settings, g, parameters));
            var row = Score(name, rerun, first, warm.Result.Feedback, null, exact: false, windows: name == "R-two" ? 2 : 4);
            SaveR(row, rerun, root.Queue, first, .010, r0.Time + duration, destination.Finish);
        }

        ReducedResult236 Score(string id, ReducedRun236 run, Window48 w, Feedback236? controller,
            Candidate236? direct, bool exact, int windows = 1)
        {
            var scores = Enumerable.Range(0, windows).Select(n => Summarize236(run.Motion, run.Initial.Time, root.Seed.Distance,
                run.Initial.XY, run.MinimumBoundary, run.MinimumGround, run.Stop, Shift231(w, n), 10).Score).ToArray();
            return new(id, scores[0], scores, run.Cost, exact, run.Digest, controller, direct);
        }

        void SaveR(ReducedResult236 result, ReducedRun236 run, Activation215[] pending, Window48 w,
            double mesh, double until, double? finish = null)
        {
            var proof = RunReduced236(lab, model, run.Initial, root.Seed.Distance, run.Commands, mesh, until,
                finish ?? w.Finish, result.Feedback is null ? null : root.ReviewAnchor);
            if (proof.Digest != run.Digest || proof.Station != run.Station || proof.End != run.End ||
                proof.MinimumGround != run.MinimumGround || proof.MinimumBoundary != run.MinimumBoundary)
                throw new InvalidDataException($"R command-only replay drift in {result.Name}.");
            var profile = Summarize236(run.Motion, run.Initial.Time, root.Seed.Distance, run.Initial.XY,
                run.MinimumBoundary, run.MinimumGround, run.Stop, w, 5).Profile;
            Save(Path.Combine(output, result.Name + ".json.gz"), new { Row = result with { Exact = true }, run.Initial, run.End,
                RootStation = root.Seed.Distance, Mesh = mesh, EndClock = until, Finish = finish ?? w.Finish,
                Pending = pending.Skip(run.Initial.Next), Tape = run.Commands, Profile = profile,
                run.Energy, CommandOnly = true, Replayed = proof.Digest }, true);
        }
    }

    private delegate Command215 ReducedController236(ReducedPlant236.State state, double station, RoadPoint road,
        ReducedPlant236.Force? previouslyApplied);

    private delegate Command215 FifoController240(ReducedPlant236.State state, double station, RoadPoint road,
        ReducedPlant236.Force? previouslyApplied, Activation215[] tape);
    private delegate bool FrontSupport240(ReducedPlant236.Step attempted, Activation215[] issued);

    private static ReducedRun236 RunReduced236(Lab38 lab, ReducedPlant236 plant,
        ReducedPlant236.State initial, double station, Activation215[] tape, double mesh, double limit, double? finish,
        double? anchor = null, ReducedController236? control = null, Action<RejectedStep239>? rejected = null, bool posture239 = false, FifoController240? live240 = null,
        FrontSupport240? support240 = null, Action<ReducedPlant236.Step>? observed240 = null)
    {
        long wall = Stopwatch.GetTimestamp(), allocations = GC.GetAllocatedBytesForCurrentThread(), enteredCpu = ThreadTicks43();
        var list = new List<Motion236>();
        var digest = new List<ReducedPlant236.State>();
        var overhead = new List<double>();
        var issued = control is not null || live240 is not null ? tape.ToList() : null;
        var s = initial;
        var prev = plant.Strip?.Project(s.XY) ?? Frame.Project(new((float)s.XY.X, (float)s.XY.Y));
        var last = plant.Clearance(lab.Track, H36Footprint, s);
        var envelope = last;
        string stop = "clock horizon";
        long plantCpu = 0, geometryCpu = 0, controllerCpu = 0, plantWall = 0, geometryWall = 0;
        int sweeps = 0;
        var energy = new EnergyR236();
        var beforeFrame = plant.Footprint(s);
        ReducedPlant236.Force? applied = null;
        double? review = anchor is { } reviewAnchor ? Review47(reviewAnchor, s.Time) : null;
        long slot = review.HasValue ? (long)Math.Round((review.Value - anchor!.Value) / Cadence38) : 0;
        if (last.Boundary < .50 || last.Ground <= 0) stop = "R initial footprint";
        while (stop == "clock horizon" && s.Time < limit - 1e-10 && station < (finish ?? double.PositiveInfinity))
        {
            if (review is { } tick && s.Time >= tick - 1e-10)
            {
                if (issued is not null)
                {
                    long t = ThreadTicks43(), w = Stopwatch.GetTimestamp();
                    var command = live240 is null ? control!(s, station, prev, applied) : live240(s, station, prev, applied, tape);
                    plant.Timing?.Add("decision", w);
                    if (s.Velocity.Norm < 4) plant.Timing?.Add("balance", w);
                    issued!.Add(new(tick, tick + ReactionSeconds216, command));
                    tape = issued.ToArray();
                    overhead.Add(Stopwatch.GetElapsedTime(w).TotalMilliseconds);
                    controllerCpu += ThreadTicks43() - t;
                }
                review = anchor!.Value + ++slot * Cadence38;
            }
            double dt = Math.Min(mesh, Math.Min(limit - s.Time, review is { } rt ? rt - s.Time : double.PositiveInfinity));
            long start = ThreadTicks43(), subWall = Stopwatch.GetTimestamp();
            var step = plant.Advance(s, tape, dt);
            var f = step.Forces;
            plantCpu += ThreadTicks43() - start;
            plantWall += Stopwatch.GetTimestamp() - subWall;
            start = ThreadTicks43();
            subWall = Stopwatch.GetTimestamp();
            var next = step.After;
            observed240?.Invoke(step);
            if (!double.IsFinite(next.Velocity.Norm + next.Rider.Norm + next.Roll) || Math.Abs(next.Roll) > Geometry215.MaxRoll ||
                Math.Abs(next.Pitch) > Geometry215.MaxPitch || Math.Abs(next.Rider.X) > .36 ||
                Math.Abs(next.Rider.Y) > .34 || Math.Abs(next.Rider.Z - .21) > .30)
            {
                stop = "R physical orientation or rider travel";
                break;
            }
            if (next.Extra is { } ext && (ext.FootExtension is < -.14 or > 1.14 || f.Rotation?.BootGap < -.085))
            {
                stop = "R left-foot travel or compression envelope";
                break;
            }
            if (next.FrontAirSeconds > .18 && !(support240?.Invoke(step, tape) ?? false))
            {
                stop = "R sustained front support loss";
                break;
            }
            var newRoad = plant.Strip?.Project(next.XY) ?? Frame.Project(new((float)next.XY.X, (float)next.XY.Y));
            var afterFrame = plant.Footprint(next);
            var travel = ReducedPlant236.Travel(step, beforeFrame, afterFrame);
            long staticStart = Stopwatch.GetTimestamp();
            var clear = plant.Clearance(lab.Track, H36Footprint, next);
            plant.Timing?.Add("static", staticStart);
            long sweepStart = Stopwatch.GetTimestamp();
            double boundary = RacingLineGeometry.SweptClearanceLowerBound(last.Boundary, clear.Boundary, travel.Boundary);
            double outer = RacingLineGeometry.SweptClearanceLowerBound(last.Outer, clear.Outer, travel.Boundary);
            double ground = plant.UsesGroundSweep239 ? plant.SweptGround239(step, last.Ground, clear.Ground) :
                RacingLineGeometry.SweptClearanceLowerBound(last.Ground, clear.Ground, travel.Ground);
            plant.Timing?.Add("sweep", sweepStart);
            sweeps++;
            geometryCpu += ThreadTicks43() - start;
            geometryWall += Stopwatch.GetTimestamp() - subWall;
            if (ground <= 0 || boundary < .50)
            {
                stop = ground <= 0 ? "R swept hard-part ground" : "R swept boundary clearance";
                rejected?.Invoke(new(step, station, last, clear, ground, boundary, travel.Ground));
                break;
            }
            station += plant.Strip is null ? Frame.UnwrapDelta(prev.ReferenceMeters, newRoad.ReferenceMeters) : newRoad.ReferenceMeters - prev.ReferenceMeters;
            var outward = new Vec214(Math.Sin(newRoad.Heading), -Math.Cos(newRoad.Heading));
            var speed = next.Velocity.Norm;
            long telemetry = Stopwatch.GetTimestamp();
            list.Add(new(next.Time, station, next.XY.X, next.XY.Y, speed * 3.6, step.Before.Active.Bike.Drive,
                plant.Strip?.Position(newRoad) ?? Frame.PhysicalPosition(newRoad), clear.Outer, outer, next.Velocity.Dot(outward), f.Tangent, next.Yaw,
                Math.Atan2(next.Velocity.Y, next.Velocity.X), next.Roll, next.RollRate, next.Steer, f.SteerRate,
                f.Curvature, f.FrontN, f.RearN, f.RearSlip, f.FxFront, f.FyFront, f.FxRear, f.FyRear, f.EngineRpm,
                next.Wheel, f.TyreWatts, f.Loss, step.Seconds)
            { YawRate = next.YawRate, RearSlipAngle = f.RearSlipAngle, FrontSlipAngle = f.FrontSlipAngle,
                BootNormal = f.Rotation?.BootNormal ?? 0,
                Attitude239 = posture239 ? new(next.Pitch, next.Extra?.PitchRate ?? 0, afterFrame.Center.Z,
                    next.Extra?.VerticalSpeed ?? 0, next.Rider, next.RiderRate, clear.Ground, ground) : null,
                Detail238 = f.Details238 is { } details ? new(details.FrontCapacity, details.RearCapacity, details.BootForce,
                    details.BootArm, details.BootDissipation, details.SoilNewtons, f.EnginePower, f.EngineLossWatts,
                    f.ClutchWatts, f.BearingWatts, f.DragWatts, f.RiderForce, f.RiderPower) : null });
            double dtAccepted = step.Seconds;
            energy = new(energy.Engine + f.EnginePower * dtAccepted, energy.Rider + f.RiderPower * dtAccepted,
                energy.Tyres + f.TyreWatts * dtAccepted, energy.Soil + f.SoilWatts * dtAccepted,
                energy.Drag + f.DragWatts * dtAccepted, energy.EngineLoss + f.EngineLossWatts * dtAccepted,
                energy.Clutch + f.ClutchWatts * dtAccepted, energy.Bearing + f.BearingWatts * dtAccepted)
            { Boot238 = energy.Boot238 + (f.Rotation?.BootDissipation ?? 0) * dtAccepted };
            plant.Timing?.Add("telemetry", telemetry);
            digest.Add(next);
            last = clear;
            envelope = (Math.Min(envelope.Boundary, boundary), Math.Min(envelope.Outer, outer), Math.Min(envelope.Ground, ground));
            beforeFrame = afterFrame;
            prev = newRoad;
            s = next;
            applied = f;
        }
        if (station >= (finish ?? double.PositiveInfinity)) stop = "completed requested horizon";
        double spent = Stopwatch.GetElapsedTime(wall).TotalSeconds;
        overhead.Sort();
        double Pct(double q) => overhead.Count == 0 ? 0 : overhead[(int)Math.Ceiling(overhead.Count * q) - 1];
        var cost = new Cost236(Seconds236(plantCpu), Seconds236(geometryCpu), Seconds236(controllerCpu),
            Seconds236(ThreadTicks43() - enteredCpu), plantWall / (double)Stopwatch.Frequency,
            geometryWall / (double)Stopwatch.Frequency, spent, GC.GetAllocatedBytesForCurrentThread() - allocations,
            list.Count, sweeps, overhead.Count, Pct(.5), Pct(.95), Pct(1))
        { Live240 = live240 is null ? null : new(Pct(.5), Pct(.95), Pct(.99), Pct(1), overhead.Count(x => x > 50), overhead.Count) };
        return new(initial, s, station, stop, envelope.Boundary, envelope.Ground, list.ToArray(),
            tape.TakeWhile(x => x.Requested <= s.Time + 1e-10).ToArray(), cost, Hash46(digest), applied,
            energy with { KineticChange = plant.Kinetic(s) - plant.Kinetic(initial) });
    }

    private static Command215 FeedbackAction236(ReducedPlant236.State s, double station, RoadPoint road, ReducedPlant236.Force? f,
        Feedback236 tune, Geometry215 g, ReducedPlant236.Parameters p)
    {
        double speed = s.Velocity.Norm;
        var v = Math.Atan2(s.Velocity.Y, s.Velocity.X);
        var preview = Frame.RoadAt(station + tune.Preview, road.OffsetMeters);
        double yawError = Difference38(preview.Heading, v);
        double roadK = Difference38(Frame.RoadAt(station + 5, road.OffsetMeters).Heading,
            Frame.RoadAt(station - 5, road.OffsetMeters).Heading) / 10;
        var actual = Frame.PhysicalPosition(road);
        double widthError = actual.InnerMeters - tune.LineFraction * actual.WidthMeters;
        double k = roadK + .98 * Difference38(road.Heading, v) / Math.Max(10, tune.Preview * .68) +
            tune.LateralResponse * widthError / (tune.Preview * tune.Preview);
        double desiredAy = Math.Clamp(speed * speed * k, -.45 * p.Friction * Gravity216, tune.InwardReserve * p.Friction * Gravity216);
        double lean = -Math.Atan2(desiredAy, Gravity216);
        double predictedRoll = s.Roll + Math.Clamp(ReactionSeconds216 * s.RollRate, -.18, .18);
        double wantedRollAccel = Math.Clamp(tune.LeanGain * (lean - predictedRoll) - tune.RateGain * s.RollRate, -10, 10);
        double height = .54;
        double rollGravity = g.Base.Mass * Gravity216 * height * Math.Sin(s.Roll);
        double rotor = g.Base.WheelInertia * s.Wheel * s.YawRate;
        double rollDamping = p.RollDamping * s.RollRate;
        double rollRider = -g.Base.RiderMass * Gravity216 * s.Rider.Y;
        double forceNeeded = (wantedRollAccel * Geometry215.RollInertia - rollGravity - rotor + rollDamping - rollRider) /
            (height * Math.Max(.49, Math.Cos(s.Roll)));
        double n = s.FrontLoad;
        double frontCap = Math.Max(30, p.Friction * n);
        double availableFront = f is { } previous
            ? previous.FyFront + .53 * (wantedRollAccel * Geometry215.RollInertia - previous.RollMoment) /
                Math.Max(.28, previous.FrontRollLever)
            : forceNeeded - (f?.FyRear ?? 0);
        double front = Math.Clamp(availableFront, -.79 * frontCap, .79 * frontCap);
        double bx = s.Velocity.X * Math.Cos(s.Yaw) + s.Velocity.Y * Math.Sin(s.Yaw);
        double by = s.Velocity.Y * Math.Cos(s.Yaw) - s.Velocity.X * Math.Sin(s.Yaw) +
            (g.Base.FrameFront.X - g.Base.RiderFraction * s.Rider.X) * s.YawRate;
        double slipScale = HandlingContact.Scale(bx, .115, p.Friction * Gravity216);
        double steer = Math.Atan2(by + .45 * s.RollRate - g.Base.RiderFraction * s.RiderRate.Y, Math.Max(1, bx)) +
            Math.Asin(Math.Clamp(front * slipScale / Math.Sqrt(Math.Max(1, frontCap * frontCap - front * front)) /
            Math.Max(3, speed), -.28, .28));
        steer = s.Active.Bike.SteeringRadians + Math.Clamp(steer - s.Active.Bike.SteeringRadians, -.050, .050);
        double sampled = Math.Max(Math.Abs(roadK), Math.Abs(yawError) / Math.Max(1, tune.Preview));
        double requestedInward = speed * speed * sampled;
        double drive = Math.Clamp(.66 + tune.AccelLead * (tune.InwardReserve * p.Friction * Gravity216 - requestedInward), 0, tune.MaximumDrive);
        drive *= 1 - .70 * Smooth37((Math.Abs(f?.RearSlip ?? 0) - .24) / .34);
        drive *= 1 - .53 * Smooth37((Math.Abs(s.Roll) - .30) / .60);
        return new(new((float)Math.Clamp(steer, -Steering217.MaximumSteeringRadians, Steering217.MaximumSteeringRadians),
            (float)drive), new(.045 + .075 * drive, -.022 * Smooth37(Math.Abs(lean) / .60), -.012 * drive));
    }
}
