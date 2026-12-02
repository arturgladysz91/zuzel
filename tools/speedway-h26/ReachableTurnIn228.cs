using System.Diagnostics;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private enum Guidance48 { Legacy, Force, EarlySlide, MeasuredExit, CoastOnly }
    private sealed record Plan48(string Id, Guidance48 Mode, Proposal47 Guide, double EntryLead, double ForceFraction,
        double CoastFraction, double Direction, double Forward, double Lateral, double Bank, double ExitTarget,
        double ExitLead, double PeakDemand);
    private sealed record Window48(double Start, double Exit, double Entry, double Apex, double NextExit, double Finish);
    private sealed record Threshold48(int Kph, double Seconds, double Meters);
    private sealed record Metrics48(double? Seconds, double? ApexSeconds, double? ExitKph, double? PeakKph,
        double? EntryKph, double? NextApexKph, double? MinimumBendKph, double? NextExitKph, double?[] StraightSpeeds,
        Threshold48[] Bands, double MeanStraightDrive, double FullStraightSeconds, double PoweredSlideSeconds,
        double FrontUnloadedSeconds, double PeakAbsCurvature, double Boundary, double Ground, double End, string Stop,
        bool Completed, double CorrectionMeters, double RollNearEntry, double HeadingNearEntry);
    private sealed record ScreenEntry48(Plan48 Plan, string Source, double ReachedPeak, Checkpoint38 Seed, Window48 Window,
        Metrics48 Metrics, RunDigest46 Digest, double ControllerCpu, double IntegrationCpu);
    private sealed record Stage48(string Stage, ScreenEntry48[] Results);
    private sealed record AuthoritySample48(double Station, double Kph, double Inward, double DemandInward,
        double Deceleration, double DesiredKph, double VelocityError, double FrontNormal, double Slip, float Drive);
    private sealed record DriveOffer48(int Rescue, float Base, float Inherited, float Final, double BaseKph, double InheritedKph);
    private sealed record DriveReview48(StateDecision44 Issued, float ActiveBefore, PaceAudit45[] Pace, DriveOffer48[] Offers);

    private static CanonicalRun46 Run48(Lab38 lab, Geometry215 g, Plan45 basis, Start47 start, Plan48 policy,
        Envelope48 envelope, double finish, List<AuthoritySample48>? audit = null,
        Func<Checkpoint38, Forces215?, Plan48>? periodic = null,
        Func<ReferenceContext44, RollReference36, RollReference36>? intervention = null,
        Func<Checkpoint38, Plan48, Func<double, double>>? outsideLine = null,
        Action<DriveReview48>? driveAudit = null)
    {
        var clock = start.Clock with { FinishMeters = finish };
        var world = new Propagator46(lab, g, clock, start.Seed);
        var queue = start.Queue;
        double tick = Review47(start.ReviewAnchor, start.Seed.State.Time);
        long slot = (long)Math.Round((tick - start.ReviewAnchor) / Cadence38);
        double? ready = null;
        while (!world.Done)
        {
            var at = world.State;
            if (at.State.Time >= tick - ReviewTolerance46)
            {
                if (Math.Abs(at.State.Time - tick) > ReviewTolerance46) throw new InvalidOperationException("Review edge crossed.");
                long cpu = ThreadTicks43(), wall = Stopwatch.GetTimestamp();
                var forces = world.Rows.LastOrDefault()?.Forces ?? start.Last;
                var active = periodic?.Invoke(at, forces) ?? policy;
                var p = active.Guide;
                var route = basis.Route with { PreviewMeters = basis.Route.PreviewMeters + p.Preview,
                    LeadMeters = basis.Route.LeadMeters + p.Lead, Damping = basis.Route.Damping + p.Damping };
                Func<double, double>? custom = outsideLine?.Invoke(at, active) ?? (p.Line is { } line ? s => Lane48(lab, basis, p, line, s) : null);
                double transfer = 1;
                var current = route;
                if (policy.Guide.Opening is { } op)
                {
                    var road = lab.Course.Mark(at.State, g).Road;
                    double offsetError = Math.Abs(Difference38(Heading38(at.State), road.Heading));
                    if (ready is null && at.Distance >= op.Handoff && forces?.Front.Normal >= 200 && offsetError < .10 &&
                        Math.Abs(at.State.Pose.Roll) < .35 && Math.Abs(g.Motion(at.State).BodyRate.X) < .85 &&
                        H36Footprint.GroundMargin(g, at.State) > .035) ready = at.Distance;
                    transfer = ready is { } r ? Smooth37((at.Distance - r) / 16) : 0;
                    current = route with { StraightKph = op.PeakKph + transfer * (route.StraightKph - op.PeakKph),
                        TurnAcceleration = op.TurnAcceleration + transfer * (route.TurnAcceleration - op.TurnAcceleration),
                        LeanScale = op.LeanScale + transfer * (route.LeanScale - op.LeanScale),
                        LeadMeters = op.Lead + transfer * (route.LeadMeters - op.Lead),
                        PreviewMeters = op.Preview + transfer * (route.PreviewMeters - op.Preview),
                        SupportReserve = op.Support * (1 - transfer) };
                }
                Func<double, double>? guide = custom is null || transfer == 0 ? null : transfer >= 1 ? custom :
                    s => (1 - transfer) * Lane44(lab, basis.Route, s) + transfer * custom(s);
                Func<ReferenceContext44, RollReference36, RollReference36>? adjust = transfer < 1 ? null :
                    active.Mode switch
                    {
                        Guidance48.Legacy when p.Drive is { } drive => (c, r) => Acceleration47(lab, g, drive, c, r),
                        Guidance48.CoastOnly when p.Drive is { } original => (c, r) => Acceleration47(lab, g,
                            original with { Coast = MeasuredCoast48(envelope, c.Body.Speed * 3.6, original.Coast) }, c, r),
                        Guidance48.Legacy or Guidance48.CoastOnly => null,
                        _ => (c, r) => Reachable48(lab, g, basis, active, envelope, forces, guide, c, r, audit)
                    };
                List<DriveOffer48>? offers = driveAudit is null ? null : [];
                List<PaceAudit45>? pace = driveAudit is null ? null : [];
                if (intervention is not null || driveAudit is not null)
                {
                    var originalAdjustment = adjust;
                    adjust = (c, r) =>
                    {
                        var inherited = originalAdjustment?.Invoke(c, r) ?? r;
                        var final = intervention?.Invoke(c, inherited) ?? inherited;
                        offers?.Add(new(c.Rescue, r.Drive, inherited.Drive, final.Drive, r.SpeedTargetKph, inherited.SpeedTargetKph));
                        return final;
                    };
                }
                var decision = Choose44(lab, g, world.Model, H36Footprint, at, forces, queue, current, basis,
                    audit: pace is null ? null : pace.Add, customLine: guide, customReference: adjust);
                world.DecisionCpu += ThreadTicks43() - cpu;
                world.Decisions.Add(decision.Note with { Milliseconds = Stopwatch.GetElapsedTime(wall).TotalMilliseconds });
                if (driveAudit is not null) driveAudit(new(decision.Note, at.State.Command.Bike.Drive, pace!.ToArray(), offers!.ToArray()));
                if (decision.Command is not { } command)
                {
                    world.Stop = decision.Note.Refusal ?? "controller refusal";
                    break;
                }
                queue = [.. queue, new(tick, tick + ReactionSeconds216, command)];
                tick = start.ReviewAnchor + ++slot * Cadence38;
            }
            world.Advance(queue);
        }
        return world.Result(policy.Id, start.Seed, queue);
    }

    private static double Lane48(Lab38 lab, Plan45 basis, Proposal47 proposal, LinePlan47 line, double station) =>
        (1 - proposal.Adoption) * Lane44(lab, basis.Route, station) + proposal.Adoption * Lane47(lab, line, station);

    private static RollReference36 Reachable48(Lab38 lab, Geometry215 g, Plan45 basis, Plan48 plan, Envelope48 envelope,
        Forces215? forces, Func<double, double>? lane, ReferenceContext44 at, RollReference36 original,
        List<AuthoritySample48>? audit)
    {
        var body = at.Body;
        double phase = at.Station - Half44 * Math.Floor(at.Station / Half44);
        double fromExit = phase - lab.Bend.Length;
        double beforeEntry = Half44 - phase;
        double cornerMeters = phase < lab.Bend.Length ? phase : -beforeEntry;
        double v = body.Speed;
        double yaw = Math.Atan2(body.Velocity.Y, body.Velocity.X);
        double velocityError = Difference38(yaw, body.Road.Heading);
        double reference = at.Station + lab.Bend.Entry;
        var force = forces is null ? null : ProjectForce42(g, at.State, forces);
        double tangential = force?.ForwardAcceleration ?? 0;
        double coast = MeasuredCoast48(envelope, v * 3.6, 1.5);
        if (at.State.Command.Bike.Drive < .08 && tangential < -.05) coast = .45 * coast - .55 * tangential;
        coast = Math.Clamp(coast * plan.CoastFraction, .20, 8);
        double mass = g.Base.Mass;
        double loaded = forces is null ? Gravity216 : (forces.Front.Normal + forces.Rear.Normal) / mass;
        double instantaneous = force?.MaximumInward ?? loaded;
        double loadAuthority = forces is null ? loaded : (forces.Front.Capacity + forces.Rear.Capacity) / mass;
        double lateral = Math.Clamp(Math.Max(.48 * loadAuthority, .55 * loadAuthority + .45 * instantaneous) *
            plan.ForceFraction, 1.5, Grip42 * Math.Max(1, loaded));

        double desired = plan.PeakDemand / 3.6;
        foreach (double ahead in new[] { 6d, 12, 21, 33, 48, 60 })
        {
            double curve = Math.Max(.001, LineAt44(lab, basis.Route, reference + ahead, lane).Curvature);
            double allowance = Math.Max(0, ahead - ReactionSeconds216 * v);
            desired = Math.Min(desired, Math.Sqrt(lateral / curve + 2 * coast * allowance));
        }

        double window = Smooth37((plan.EntryLead - beforeEntry) / 14) * (1 - Smooth37((cornerMeters - 12) / 30));
        if (phase < lab.Bend.Length && phase < 45 && plan.Mode != Guidance48.MeasuredExit)
            window = Math.Max(window, 1 - Smooth37((phase - 12) / 20));
        double release = Smooth37((fromExit + plan.ExitLead) / 7);
        double power = Math.Clamp(.22 + .60 * (desired - v), 0, 1);
        double exitPower = Math.Clamp(.25 + .44 * (plan.ExitTarget / 3.6 - v), 0, 1);
        double ready = Smooth37((at.FrontLoad - 65) / 250) * Smooth37((at.Aperture + .018) / .16) *
            (1 - .50 * Smooth37((Math.Abs(at.Slip) - .24) / .42));
        double correction = Math.Clamp(-velocityError * plan.Direction / Math.Max(8, v * .55), -.012, .012);
        double curv = Math.Clamp(original.Curvature + window * correction, -.022, .078);
        double tilt = -Math.Atan(v * v * curv / Gravity216);
        double lean = original.Roll + window * plan.Bank * (tilt - original.Roll);
        if (at.Aperture < .075 && at.RollRate < -.16) lean += (.075 - at.Aperture) * .65;
        lean = Math.Clamp(lean, at.Floor, .43);
        var rider = original.Rider + new Vec215(plan.Forward * Math.Max(window, release) * (.25 + .75 * (1 - ready)),
            plan.Lateral * window * Math.Clamp(velocityError * 6 + .35, -1, 1), -.012 * window);
        rider = rider with { X = Math.Clamp(rider.X, -Command215.MaximumForwardTarget, Command215.MaximumForwardTarget),
            Y = Math.Clamp(rider.Y, -Command215.MaximumLateralTarget, Command215.MaximumLateralTarget),
            Z = Math.Clamp(rider.Z, -Command215.MaximumVerticalTarget, Command215.MaximumVerticalTarget) };
        double drive = original.Drive;
        if (fromExit < 0 && fromExit >= -plan.ExitLead)
            drive = Math.Max(drive, exitPower * ready * release);
        if (fromExit >= 0)
            drive += release * (power * (.40 + .60 * ready) - drive);
        if (cornerMeters >= 0 && cornerMeters < 28 && (plan.Mode is Guidance48.Force or Guidance48.EarlySlide))
            drive = Math.Min(drive, power * (.22 + .78 * ready));
        if (at.Rescue > 0 || (at.RollRate < -.45 && at.Aperture < -.045))
            drive = Math.Min(original.Drive, drive);
        var result = original with { Curvature = curv, Roll = lean, Drive = (float)Math.Clamp(drive, 0, 1),
            Rider = rider, SpeedTargetKph = desired * 3.6 };
        audit?.Add(new(at.Station, v * 3.6, lateral, curv * v * v, coast, result.SpeedTargetKph,
            velocityError, at.FrontLoad, at.Slip, result.Drive));
        return result;
    }

    private static double MeasuredCoast48(Envelope48 envelope, double speed, double fallback)
    {
        var bin = envelope.Coast.Where(c => c.Samples > 0).MinBy(c => Math.Abs((c.MinKph + c.MaxKph) * .5 - speed));
        return Math.Clamp(bin?.Mean ?? fallback, .20, 8);
    }

    private static double PhaseOrigin48(double station, double radiusPhase) =>
        Half44 * Math.Floor((station + radiusPhase) / Half44);

    private static Window48 Window48At(Lab38 lab, Start47 start, double phaseOrigin) => new(start.Seed.Distance,
        phaseOrigin + lab.Bend.Length, phaseOrigin + Half44, phaseOrigin + Half44 + .53 * lab.Bend.Length,
        phaseOrigin + Half44 + lab.Bend.Length, phaseOrigin + Half44 + lab.Bend.Length + 22);

    private static Metrics48 Observe48(Geometry215 g, CanonicalRun46 run, Window48 w)
    {
        var f = run.Motion.Flight;
        var steps = f.Steps;
        if (steps.Length == 0) return new(null, null, null, null, null, null, null, null, new double?[8], [],
            0, 0, 0, 0, 0, f.Boundary, f.Ground, f.Final.Distance, f.Stop, false, 0, 0, 0);
        double? Value(double s, Func<State215, double> read)
        {
            if (s < w.Start - 1e-8 || s > f.Final.Distance) return null;
            int i = Index43(f.Distances, s);
            var row = steps[i];
            double before = i == 0 ? w.Start : f.Distances[i - 1];
            double blend = Math.Clamp((s - before) / Math.Max(1e-8, f.Distances[i] - before), 0, 1);
            return read(row.Before) + blend * (read(row.After) - read(row.Before));
        }
        double? Kph(double s) => Value(s, state => Speed38(state, g));
        double? Elapsed(double s) => Value(s, state => state.Time) - run.Motion.Seed.State.Time;
        var straight = steps.Zip(f.Distances).Where(x => x.Second >= w.Exit && x.Second <= w.Entry).ToArray();
        var turn = steps.Zip(f.Distances).Where(x => x.Second >= w.Entry && x.Second <= w.NextExit).ToArray();
        var bands = new[] { 100, 110, 120 }.Select(kph =>
        {
            var over = straight.Where(x => Speed38(x.First.Midpoint, g) >= kph).Select(x => x.First).ToArray();
            return new Threshold48(kph, over.Sum(r => r.Plan.Duration), over.Sum(r => (r.After.Center - r.Before.Center).Plane.Norm));
        }).ToArray();
        double straightTime = straight.Sum(x => x.First.Plan.Duration);
        var near = steps[Index43(f.Distances, w.Entry)].After;
        return new(Elapsed(w.Finish), Elapsed(w.Apex), Kph(w.Exit), straight.Length == 0 ? null : straight.Max(x => Speed38(x.First.After, g)),
            Kph(w.Entry), Kph(w.Apex), turn.Length == 0 ? null : turn.Min(x => Speed38(x.First.After, g)), Kph(w.NextExit),
            [.. Enumerable.Range(0, 7).Select(i => Kph(w.Exit + 10 * i)), Kph(w.Entry)], bands,
            straightTime <= 0 ? 0 : straight.Sum(x => x.First.Before.Command.Bike.Drive * x.First.Plan.Duration) / straightTime,
            straight.Where(x => x.First.Before.Command.Bike.Drive >= .99).Sum(x => x.First.Plan.Duration),
            steps.Where(r => r.Before.Command.Bike.Drive >= .35 && Math.Abs(SlipAngle38(r.Midpoint)) >= .10).Sum(r => r.Plan.Duration),
            steps.Where(r => r.Forces.Front.Normal < 100).Sum(r => r.Plan.Duration),
            steps.Max(r => Math.Abs(Difference38(Heading38(r.After), Heading38(r.Before))) /
                Math.Max(1e-8, (r.After.Center - r.Before.Center).Plane.Norm)), f.Boundary, f.Ground, f.Final.Distance, f.Stop,
            f.Final.Distance >= w.Finish, straight.Where(x => Math.Abs(RollRate36(x.First.After, g.Motion(x.First.After).BodyRate)) > .25 ||
                Math.Abs(x.First.Forces.SteerRate) > .25).Sum(x => (x.First.After.Center - x.First.Before.Center).Plane.Norm),
            near.Pose.Roll, Difference38(Heading38(near), Frame.Project(new((float)near.Center.X, (float)near.Center.Y)).Heading));
    }
}
