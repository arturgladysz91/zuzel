using System.Diagnostics;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private const string Base47 = "aae6ef6bd4ef6d9c52834dfb32dc93b22a2dc944";
    private readonly record struct ArcLine47(double Entry, double Apex, double Exit, double ApexAt,
        double ExitSlope, double SettleAt, double TurnIn);
    private sealed record LinePlan47(string Family, ArcLine47 First, ArcLine47 Second);
    private sealed record DrivePlan47(double Onset, double PeakKph, double NextEntryKph, double Preparation,
        double Coast, double Build, double Posture, double Bank, bool Diagnostic = false, bool UseMeasuredReserve = false);
    private sealed record Opening47(double PeakKph, double TurnAcceleration, double LeanScale, double Support,
        double Preview, double Lead, double Handoff);
    private sealed record Proposal47(string Id, LinePlan47? Line, DrivePlan47? Drive, double Preview = 0,
        double Damping = 0, Limit45 Ablation = Limit45.None, double Adoption = 1, double Lead = 0,
        bool ReleaseRecoveryDrive = false, Opening47? Opening = null);
    private sealed record Start47(Checkpoint38 Seed, Activation215[] Queue, ClockPlan46 Clock,
        Forces215? Last, double ReviewAnchor);
    private sealed record Profile47(double Station, double Time, double X, double Y, double Kph, double Drive,
        double Heading, double Direction, double Beta, double Roll, double Yaw, double Curvature,
        double Offset, double Acceleration, double Front, double Rear, double Fx, double Fy, double Slip,
        double Steering, double SteeringRate, double Energy, double MusclePower, double Boundary, double Ground);
    private sealed record Trial47(Proposal47 Proposal, string Stop, double Start, double End, double? ApexSeconds,
        double? CompleteSeconds, double? ExitKph, double? PeakKph, double? NextEntryKph, double? NextExitKph,
        double?[] SpeedMarks, double? FirstAcceleration, double? FullDriveAt, double Boundary, double Ground,
        int Steps, int Attempts, double ControllerCpu, double IntegrationCpu, bool Complete,
        double? PreparationAt, double? ReduceAt);
    private sealed record Screen47(string Stage, double Apex, double Exit, double NextEntry, double End, Trial47[] Results);
    private sealed record Witness47(Trial47 Trial, Profile47[] Profile, StateDecision44[] Decisions,
        Checkpoint38 Seed, Activation215[] Tape, ClockPlan46 Clock, Stamp46[] Schedule,
        RunDigest46 Digest, bool? ReplayEqual, object? Rejected);

    private static void LineStudy227(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        var geometry = lab.Geometry(true);
        var baseline = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        switch (arguments.FirstOrDefault())
        {
            case "audit": AuditLine47(lab, geometry, baseline, output); break;
            case "track": ExportTrack47(lab, baseline, output); break;
            case "screen": SearchLine47(lab, geometry, baseline, output, "screen", arguments.Skip(1).ToArray()); break;
            case "refine": SearchLine47(lab, geometry, baseline, output, "refine", arguments.Skip(1).ToArray()); break;
            case "pace": SearchLine47(lab, geometry, baseline, output, "pace", arguments.Skip(1).ToArray()); break;
            case "reserve": SearchLine47(lab, geometry, baseline, output, "reserve", arguments.Skip(1).ToArray()); break;
            case "factorial": Factorial47(lab, geometry, baseline, output, arguments.Skip(1).ToArray()); break;
            case "witness": WitnessTrials47(lab, geometry, baseline, output, arguments.Skip(1).ToArray()); break;
            case "cohorts": Cohorts47(lab, geometry, baseline, output, "confirmed-"); break;
            case "opening": OpeningScreen47(lab, geometry, baseline, output); break;
            case "autonomy": Autonomy47(lab, geometry, baseline, output, arguments.Skip(1).ToArray()); break;
            default: throw new ArgumentException("Use audit, track, screen, refine, pace, reserve, factorial, witness, cohorts, opening or autonomy.");
        }
    }

    private static string ArchivePath47(Lab38 lab) => Source46(lab, 226, "H44-A225-declared-four.json.gz");
    private static ProcessInput46 ArchiveClock47(Lab38 lab) =>
        Read199<ProcessInput46>(Source46(lab, 226, "H44-A225-four-process-input.json.gz"));

    private static double Review47(double anchor, double time) =>
        anchor + Math.Max(0, Math.Ceiling((time - anchor - ReviewTolerance46) / Cadence38)) * Cadence38;

    private static Start47 HistoricalStart47(Lab38 lab, Geometry215 g, Evidence39 evidence, ProcessInput46 archive,
        double station, bool last = false)
    {
        double anchor = archive.Clock.Review!.Anchor!.Value;
        int index = last ? evidence.Rows.Length - 1 : Array.FindIndex(evidence.Rows,
            r => r.ReferenceMeters >= station && Math.Abs(Review47(anchor, r.State.Time) - r.State.Time) <= ReviewTolerance46);
        if (index < 1) throw new InvalidOperationException("Reached review state missing from #226.");
        var row = evidence.Rows[index];
        if (archive.Steps[index].Time != row.State.Time) throw new InvalidOperationException("Archive schedule differs from telemetry.");
        var previous = lab.Engine(g).Step(evidence.Rows[index - 1].State, evidence.Commands, archive.Steps[index].AcceptedRequest);
        if (previous.After != row.State) throw new InvalidOperationException("Cannot reconstruct the last accepted force sample.");
        double review = Review47(anchor, row.State.Time);
        var prefix = evidence.Commands.Where(x => x.Requested < review - ReviewTolerance46).ToArray();
        if (prefix.Length < row.State.Next) throw new InvalidOperationException("Matched state has a missing active command.");
        return new(new(row.State, row.ReferenceMeters), prefix, archive.Clock, previous.Forces, anchor);
    }

    private static CanonicalRun46 RunLine47(Lab38 lab, Geometry215 g, Plan45 baseline, Start47 start,
        Proposal47 proposal, double finish, Action<PaceAudit45>? observe = null)
    {
        var clock = start.Clock with { FinishMeters = finish };
        var model = new Propagator46(lab, g, clock, start.Seed);
        var queue = start.Queue;
        var plan = baseline with { Ablation = proposal.Ablation };
        var route = plan.Route with { PreviewMeters = plan.Route.PreviewMeters + proposal.Preview,
            Damping = plan.Route.Damping + proposal.Damping, LeadMeters = plan.Route.LeadMeters + proposal.Lead };
        Func<double, double>? guide = proposal.Line is { } line ? s =>
            (1 - proposal.Adoption) * Lane44(lab, plan.Route, s) + proposal.Adoption * Lane47(lab, line, s) : null;
        Func<ReferenceContext44, RollReference36, RollReference36>? adjust = proposal.Drive is { } drive ?
            (context, original) => Acceleration47(lab, g, drive, context, original) : null;
        double review = Review47(start.ReviewAnchor, start.Seed.State.Time);
        long slot = (long)Math.Round((review - start.ReviewAnchor) / Cadence38);
        while (!model.Done)
        {
            var at = model.State;
            if (at.State.Time >= review - ReviewTolerance46)
            {
                if (Math.Abs(at.State.Time - review) > ReviewTolerance46)
                    throw new InvalidOperationException("A decision crossed the declared review edge.");
                if (g.GameOptions is { SkipReviewEvery: > 0 } cadence && slot > 0 && slot % cadence.SkipReviewEvery == 0)
                {
                    review = start.ReviewAnchor + ++slot * Cadence38;
                    continue;
                }
                long cpu = ThreadTicks43(), wall = Stopwatch.GetTimestamp();
                var previous = model.Rows.LastOrDefault()?.Forces ?? start.Last;
                var opening = proposal.Opening;
                double transfer = opening is null ? 1 : Smooth37((at.Distance - opening.Handoff) / 14);
                var current = opening is null || transfer >= 1 ? route : route with
                {
                    StraightKph = opening.PeakKph + transfer * (route.StraightKph - opening.PeakKph),
                    TurnAcceleration = opening.TurnAcceleration + transfer * (route.TurnAcceleration - opening.TurnAcceleration),
                    LeanScale = opening.LeanScale + transfer * (route.LeanScale - opening.LeanScale),
                    LeadMeters = opening.Lead + transfer * (route.LeadMeters - opening.Lead),
                    PreviewMeters = opening.Preview + transfer * (route.PreviewMeters - opening.Preview),
                    SupportReserve = opening.Support * (1 - transfer)
                };
                Func<double, double>? trackedLine = guide is null || transfer == 0 ? null : transfer >= 1 ? guide :
                    s => (1 - transfer) * Lane44(lab, plan.Route, s) + transfer * guide(s);
                var choice = Choose44(lab, g, model.Model, H36Footprint, at, previous, queue,
                    current, plan, observe, trackedLine, transfer >= 1 ? adjust : null,
                    trimRecoveryDrive: !proposal.ReleaseRecoveryDrive);
                model.DecisionCpu += ThreadTicks43() - cpu;
                model.Decisions.Add(choice.Note with { Milliseconds = Stopwatch.GetElapsedTime(wall).TotalMilliseconds });
                if (choice.Command is not { } command)
                {
                    model.Stop = choice.Note.Refusal ?? "controller refusal";
                    break;
                }
                if (g.GameOptions is { RiderAccuracy: < 1 } skill)
                {
                    double steering = at.State.Steer + skill.RiderAccuracy * (command.Bike.SteeringRadians - at.State.Steer);
                    command = command with { Bike = command.Bike with { SteeringRadians = (float)steering } };
                }
                queue = [.. queue, new(review, review + ReactionSeconds216, command)];
                review = start.ReviewAnchor + ++slot * Cadence38;
            }
            model.Advance(queue);
        }
        return model.Result(proposal.Id, start.Seed, queue);
    }

    private static double Lane47(Lab38 lab, LinePlan47 line, double reference)
    {
        double phase = reference - lab.Bend.Entry;
        int bend = (int)Math.Floor(phase / Half44);
        phase -= bend * Half44;
        var a = (bend & 1) == 0 ? line.First : line.Second;
        var next = (bend & 1) == 0 ? line.Second : line.First;
        double exit = lab.Bend.Length;
        double settle = Math.Min(Half44 - next.TurnIn - 4, exit + a.SettleAt);
        double wide = Half44 - next.TurnIn;
        double first = a.Entry - .75;
        double last = next.Entry - .75;
        if (phase < a.ApexAt) return Hermite47(first, a.Apex, -.035, 0, a.ApexAt, phase);
        if (phase < exit) return Hermite47(a.Apex, a.Exit, 0, a.ExitSlope, exit - a.ApexAt, phase - a.ApexAt);
        double stableLane = Math.Max(a.Exit + .15, next.Entry - .25);
        if (phase < settle) return Hermite47(a.Exit, stableLane, a.ExitSlope, 0, settle - exit, phase - exit);
        if (phase < wide) return Lerp44(stableLane, next.Entry, (phase - settle) / (wide - settle));
        return Hermite47(next.Entry, last, 0, -.035, next.TurnIn, phase - wide);
    }

    private static double Hermite47(double a, double b, double da, double db, double length, double x)
    {
        double t = Math.Clamp(x / length, 0, 1);
        double t2 = t * t, t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * a + (t3 - 2 * t2 + t) * length * da +
            (3 * t2 - 2 * t3) * b + (t3 - t2) * length * db;
    }

    private static RollReference36 Acceleration47(Lab38 lab, Geometry215 g, DrivePlan47 plan,
        ReferenceContext44 at, RollReference36 reference)
    {
        double phase = at.Station - Half44 * Math.Floor(at.Station / Half44);
        double fromExit = phase - lab.Bend.Length;
        double toEntry = Half44 - phase;
        if (fromExit < -plan.Onset) return reference;
        if (plan.Diagnostic) return reference with { Drive = 1 };
        if (at.Rescue > 0) return reference;
        double speed = at.Body.Speed;
        double requested = Math.Min(plan.PeakKph / 3.6, Math.Sqrt(Math.Pow(plan.NextEntryKph / 3.6, 2) +
            2 * plan.Coast * Math.Max(0, toEntry - plan.Preparation)));
        double pace = Math.Clamp(.30 + .55 * (requested - speed), 0, 1);
        double blend = Smooth37((fromExit + plan.Onset) / plan.Build);
        double unload = Smooth37((at.FrontLoad - 65) / 225);
        double slipReserve = Math.Clamp(1 - .95 * Math.Max(0, at.Slip - .36), .24, 1);
        double rollReserve = Smooth37((at.Aperture + .018) / .12);
        double drive = pace * slipReserve * (.52 + .48 * unload) * (.55 + .45 * rollReserve);
        if (plan.UseMeasuredReserve)
        {
            double roadAngle = Math.Abs(Difference38(Heading38(at.State), at.Body.Road.Heading));
            double settled = (1 - Smooth37((Math.Abs(at.State.Pose.Roll) - .22) / .31)) *
                (1 - Smooth37((roadAngle - .05) / .13));
            double positive = Math.Max(0, drive - reference.Drive);
            drive -= positive * (1 - settled * (.32 + .68 * unload));
        }
        if (at.Aperture < -.05 && at.RollRate < -.50) drive = Math.Min(drive, .15);
        var rider = reference.Rider + new Vec215(plan.Posture * blend * (1 - unload), 0, -.012 * blend);
        rider = rider with { X = Math.Clamp(rider.X, -Command215.MaximumForwardTarget, Command215.MaximumForwardTarget),
            Z = Math.Clamp(rider.Z, -Command215.MaximumVerticalTarget, Command215.MaximumVerticalTarget) };
        double roll = Math.Max(at.Floor, reference.Roll + plan.Bank * blend * (1 - rollReserve));
        return reference with { Drive = (float)(reference.Drive + blend * (drive - reference.Drive)),
            Rider = rider, Roll = roll, SpeedTargetKph = requested * 3.6 };
    }

    private static Profile47[] ProfileLine47(Lab38 lab, Geometry215 g, CanonicalRun46 run, int stride = 8)
    {
        var f = run.Motion.Flight;
        return f.Steps.Select((r, i) => (r, i)).Where(x => x.i % stride == 0 || x.i == f.Steps.Length - 1).Select(x =>
        {
            var (r, i) = x;
            var s = r.After;
            var road = lab.Course.Mark(s, g).Road;
            double dt = r.Plan.Duration;
            double speed = Speed38(s, g) / 3.6;
            double heading = s.Pose.Yaw, direction = Heading38(s);
            var v = r.Midpoint.Momentum.Plane / g.Base.Mass;
            var a = (s.Momentum - r.Before.Momentum).Plane / (g.Base.Mass * dt);
            var tyre = r.Forces.Front.Force + r.Forces.Rear.Force;
            var frame = s.Pose.Apply(Vec215.Forward).Plane;
            frame /= Math.Max(1e-8, frame.Norm);
            return new Profile47(f.Distances[i], s.Time, s.Center.X, s.Center.Y, 3.6 * speed, r.Before.Command.Bike.Drive,
                heading, direction, Difference38(direction, heading), s.Pose.Roll, lab.Course.Mark(s, g).AngularVelocity,
                v.Cross(a) / Math.Max(1e-8, Math.Pow(v.Norm, 3)), road.OffsetMeters, v.Dot(a) / Math.Max(1e-8, v.Norm),
                r.Forces.Front.Normal, r.Forces.Rear.Normal, tyre.Plane.Dot(frame), frame.Cross(tyre.Plane), r.Forces.RearSlip,
                s.Steer, r.Forces.SteerRate, r.EnergyResidual, r.Forces.LeftFoot?.AbsoluteMusclePower ?? Math.Abs(r.ActuatorPower),
                H36Footprint.Clearance(lab.Track, g, s, true), H36Footprint.GroundMargin(g, s));
        }).ToArray();
    }

    private static Trial47 ScoreLine47(Geometry215 g, CanonicalRun46 run, Proposal47 proposal,
        double start, double apex, double exit, double next, double nextExit, double finish, double? firstApex = null)
    {
        var f = run.Motion.Flight;
        double? At(double station, Func<State215, double> read)
        {
            if (f.Steps.Length == 0 || station > f.Final.Distance) return null;
            int i = Index43(f.Distances, station);
            var after = f.Steps[i].After;
            var before = f.Steps[i].Before;
            double s0 = i == 0 ? start : f.Distances[i - 1];
            double stretch = Math.Max(1e-8, f.Distances[i] - s0);
            return read(before) + Math.Clamp((station - s0) / stretch, 0, 1) * (read(after) - read(before));
        }
        double? AtSpeed(double x) => At(x, s => Speed38(s, g));
        double? zero = firstApex is { } initialApex ? At(initialApex, s => s.Time) : run.Motion.Seed.State.Time;
        double? Seconds(double x) => At(x, s => s.Time) - zero;
        var straight = f.Steps.Zip(f.Distances).Where(x => x.Second >= exit && x.Second <= next).ToArray();
        var prior = f.Steps.Zip(f.Distances).Where(x => x.Second >= exit - 45 && x.Second <= next).ToArray();
        double elapsed = 0, startAcceleration = 0;
        double? first = null;
        foreach (var (step, distance) in prior)
        {
            if (step.Before.Command.Bike.Drive <= .50 ||
                (Speed38(step.After, g) - Speed38(step.Before, g)) / (3.6 * step.Plan.Duration) <= 1)
            {
                elapsed = 0;
                continue;
            }
            if (elapsed == 0) startAcceleration = distance;
            elapsed += step.Plan.Duration;
            if (elapsed < .20) continue;
            first = startAcceleration;
            break;
        }
        return new(proposal, f.Stop, start, f.Final.Distance, Seconds(apex), Seconds(finish), AtSpeed(exit),
            straight.Length == 0 ? null : straight.Max(x => Speed38(x.First.After, g)), AtSpeed(next), AtSpeed(nextExit),
            [.. Enumerable.Range(0, 6).Select(i => AtSpeed(exit + 10 * i)), AtSpeed(next)], first,
            prior.Where(x => x.First.Before.Command.Bike.Drive > .99).Select(x => (double?)x.Second).FirstOrDefault(),
            f.Boundary, f.Ground, f.Steps.Length, run.Decisions.Length, run.ControllerCpu, run.IntegrationCpu,
            f.Final.Distance >= finish, run.Decisions.Where(x => x.Station > exit && x.Station < next &&
                x.AimSpeed < (proposal.Drive?.PeakKph ?? 90.08) - 2).Select(x => (double?)x.Station).FirstOrDefault(),
            run.Decisions.Zip(run.Decisions.Skip(1)).Where(x => x.Second.Station > exit && x.Second.Station < next &&
                x.First.Drive - x.Second.Drive > .12).Select(x => (double?)x.Second.Station).FirstOrDefault());
    }
}
