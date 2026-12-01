namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record ArchiveTarget47(StateDecision44[] Decisions);
    private sealed record Approach47(int Bend, double Entry, double Apex, double ExitPhaseStart, double Exit, double NextEntry);
    private sealed record DriveProbe47(int Bend, double Station, double Time, double Delay, double ActiveFullSeconds,
        double SpeedBefore, double SpeedAfter, double Boundary, double Ground, bool Reached, string Stop);
    private sealed record CandidateCommands47(Checkpoint38 Seed, Activation215[] Tape, ClockPlan46 Clock,
        double? ControllerStop, Stamp46[] Schedule);

    private static Approach47[] Course47(Lab38 lab) => Enumerable.Range(0, 8).Select(i =>
    {
        var bend = Map199.At(lab.Bend.Lap + i / 2, i % 2);
        double origin = lab.Bend.Entry;
        return new Approach47(i + 1, bend.Entry - origin, bend.Entry + .53 * bend.Length - origin,
            Map199.Sections(bend)[^2] - origin, bend.Exit - origin, bend.NextEntry - origin);
    }).ToArray();

    private static void AuditLine47(Lab38 lab, Geometry215 g, Plan45 baseline, string output)
    {
        var archive = ArchiveClock47(lab);
        var evidence = Read199<Evidence39>(ArchivePath47(lab));
        if (evidence.Rows.Length != archive.Expected.Steps || evidence.Rows[^1].State != archive.Expected.End.State)
            throw new InvalidOperationException("The archive is not the independent #226 witness.");
        var lap = Course47(lab);
        ExportTrack47(lab, baseline, output);

        var observations = evidence.Rows.Select((r, i) =>
        {
            var s = r.State;
            double dt = archive.Steps[i].Executed;
            var older = i == 0 ? evidence.Seed : evidence.Rows[i - 1].State;
            var velocity = s.Momentum.Plane / g.Base.Mass;
            double acceleration = (velocity.Norm - older.Momentum.Plane.Norm / g.Base.Mass) / dt;
            var impulse = (s.Momentum - older.Momentum).Plane / (g.Base.Mass * dt);
            double curvature = velocity.Cross(impulse) / Math.Max(1e-8, Math.Pow(velocity.Norm, 3));
            var mark = lab.Course.Mark(s, g).Road;
            var f = (r.FrontForce + r.RearForce).Plane;
            var forward = s.Pose.Apply(Vec215.Forward).Plane;
            forward /= Math.Max(1e-8, forward.Norm);
            return new { Station = r.ReferenceMeters, s.Time, s.Center.X, s.Center.Y, Offset = mark.OffsetMeters,
                Kph = velocity.Norm * 3.6, r.ActiveDrive, r.RequestedDrive, Heading = r.Yaw, Direction = r.VelocityHeading,
                r.HeadingError, Beta = r.VehicleSlip, r.Roll, r.RollRate, YawRate = r.YawRate, Curvature = curvature,
                Steer = s.Steer, r.SteerRate, Acceleration = acceleration, r.FrontNormal, r.RearNormal,
                Fx = f.Dot(forward), Fy = forward.Cross(f), r.RearForce, r.FrontForce, r.FootForce, r.InternalRiderForce,
                r.ContactSlip, r.SolverSlip, r.Rpm, r.Torque, r.EnginePower, r.ContactAndDragLoss, r.ActivePower,
                r.Pitch, r.PitchRate, r.SweptBoundary, r.SweptGround, r.EnergyResidual, Duration = dt };
        });
        Save(Path.Combine(output, "A225-trajectory.json.gz"), new { archive.Expected, Rows = observations }, true);
        ProbeFullDrive47(lab, g, archive, evidence, lap, output);
    }

    private static void ExportTrack47(Lab38 lab, Plan45 baseline, string output)
    {
        var source = Read199<ArchiveTarget47>(Source46(lab, 226, "H44-A225-declared.json.gz"));
        Save(Path.Combine(output, "track-and-reference.json"), new
        {
            Base = Base47, Lap = Frame.LapMeters, Pair = Half44, Approaches = Course47(lab), baseline.Route,
            Geometry = Enumerable.Range(0, (int)Math.Ceiling(Frame.LapMeters / .20) + 1).Select(i =>
            {
                double station = Math.Min(Frame.LapMeters, i * .20);
                double onTrack = station + lab.Bend.Entry;
                var axis = Frame.At(onTrack, 0);
                var inner = Frame.At(onTrack, -1).Position;
                var outer = Frame.At(onTrack, Frame.PhysicalWidthMeters(axis.Road) - 1).Position;
                var target = Frame.At(onTrack, Lane44(lab, baseline.Route, onTrack)).Position;
                return new { Station = station, InnerX = inner.X, InnerY = inner.Y, OuterX = outer.X,
                    OuterY = outer.Y, TargetX = target.X, TargetY = target.Y };
            }),
            Takeover = source.Decisions[0].Station, source.Decisions
        });
    }

    private static void ProbeFullDrive47(Lab38 lab, Geometry215 g, ProcessInput46 archive, Evidence39 evidence,
        Approach47[] lap, string output)
    {
        var events = evidence.Commands;
        var reviews = events.Select(c => c.Requested).ToArray();
        var runs = lap.SelectMany(a => Enumerable.Range(0, 17).Select(n => (a, station: a.Exit - 20 + 3 * n)))
            .AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(probe =>
        {
            int i = Array.FindIndex(evidence.Rows, r => r.ReferenceMeters >= probe.station && IsReview(r.State.Time));
            if (i < 0) throw new InvalidOperationException("A225 full-drive matched review missing.");
            var row = evidence.Rows[i];
            const double horizon = .24;
            double finish = row.State.Time + horizon;
            var tape = events.Where(x => x.Requested < finish).Select(x =>
                x.Requested < row.State.Time - ReviewTolerance46 ? x : x with
                { Command = x.Command with { Bike = x.Command.Bike with { Drive = 1 } } }).ToArray();
            var clock = archive.Clock with { FinishMeters = null };
            var reference = new ReferenceTape46($"probe-{probe.a.Bend}", new(row.State, row.ReferenceMeters),
                tape, finish, null, "#226 A225 reached checkpoint");
            var run = ReplayCanonical46(lab, g, reference, clock, controllerStop: finish);
            var f = run.Motion.Flight;
            double full = f.Steps.Where(r => r.Before.Command.Bike.Drive > .99).Sum(r => r.Plan.Duration);
            return new DriveProbe47(probe.a.Bend, row.ReferenceMeters, row.State.Time, ReactionSeconds216, full,
                Speed38(row.State, g), Speed38(f.Final.State, g), f.Boundary, f.Ground,
                f.Final.State.Time >= finish && full >= horizon - ReactionSeconds216 - .004, f.Stop);
        }).ToArray();
        Save(Path.Combine(output, "A225-full-drive-opportunities.json"), new
        { Horizon = .24, Method = "Paired reached reviews with archived steering and posture, stock plant and strict swept clearance", Cases = runs });

        bool IsReview(double time)
        {
            int index = Array.BinarySearch(reviews, time);
            if (index >= 0) return true;
            index = ~index;
            return index < reviews.Length && Math.Abs(reviews[index] - time) <= ReviewTolerance46 ||
                index > 0 && Math.Abs(reviews[index - 1] - time) <= ReviewTolerance46;
        }
    }

    private static void Cohorts47(Lab38 lab, Geometry215 g, Plan45 baseline, string output, string prefix = "")
    {
        var candidates = new[] { "screen", "refine", "pace", "reserve" }
            .Where(stage => File.Exists(Path.Combine(output, $"{stage}-trials.json")))
            .SelectMany(stage => ScreenInput47(output, stage).Results).ToArray();
        var h = Horizon47(lab);
        ExitPotential47(lab, g, baseline, output, ArchiveClock47(lab), candidates, h.Exit, h.Next, h.NextExit, h.Apex, h.Finish, prefix);
    }

    private static void ExitPotential47(Lab38 lab, Geometry215 g, Plan45 baseline, string output, ProcessInput46 archive,
        Trial47[] trials, double exit, double next, double nextExit, double apex, double finish, string prefix)
    {
        var eligible = trials.Where(x => x.ExitKph is not null && x.End > exit + 2).ToArray();
        var evidence = Read199<Evidence39>(ArchivePath47(lab));
        var bins = new[] { 75, 80, 85, 90 }.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(kph =>
        {
            var top = eligible.Where(x => Math.Abs(x.ExitKph!.Value - kph) < 2.5)
                .OrderBy(x => Math.Abs(x.ExitKph!.Value - kph)).ThenByDescending(x => x.Complete).FirstOrDefault();
            if (top is null) return new { Requested = kph, Source = (Trial47?)null, Diagnostic = (Trial47?)null,
                Recoverable = (Trial47?)null, SameReachedState = false };
            string path = Path.Combine(output, "trials", top.Proposal.Id + "-commands.json.gz");
            CandidateCommands47 recorded;
            if (File.Exists(path)) recorded = Read199<CandidateCommands47>(path);
            else
            {
                var at = HistoricalStart47(lab, g, evidence, archive, top.Start - 1e-8);
                var source = RunLine47(lab, g, baseline, at, top.Proposal, finish);
                if (source.Motion.Flight.Final.Distance != top.End)
                    throw new InvalidOperationException("Selected exit cohort did not reproduce its screening motion.");
                recorded = new(at.Seed, source.Motion.Tape, at.Clock with { FinishMeters = finish },
                    ControllerStop46(source), source.Schedule);
            }
            var original = new ReferenceTape46(top.Proposal.Id, recorded.Seed, recorded.Tape, recorded.Clock.RawEnd!.Value,
                recorded.Clock.FinishMeters, "H46 original apex maneuver");
            var replay = ReplayCanonical46(lab, g, original, recorded.Clock, controllerStop: recorded.ControllerStop);
            var anchor = archive.Clock.Review!.Anchor!.Value;
            int i = Array.FindIndex(replay.Motion.Flight.Steps,
                r => Math.Abs(Review47(anchor, r.After.Time) - r.After.Time) <= ReviewTolerance46 &&
                    r.After.Time >= replay.Motion.Flight.Steps[Index43(replay.Motion.Flight.Distances, exit)].After.Time);
            if (i < 0) throw new InvalidOperationException("No physically reached exit review.");
            var row = replay.Motion.Flight.Steps[i];
            var start = new Start47(new(row.After, replay.Motion.Flight.Distances[i]),
                recorded.Tape.Where(x => x.Requested < row.After.Time - ReviewTolerance46).ToArray(),
                recorded.Clock, row.Forces, anchor);
            var unrestricted = top.Proposal with { Id = $"exit-{kph}-diagnostic",
                Drive = Drive47(4, 140) with { Onset = 0, Diagnostic = true } };
            var recoverable = top.Proposal with { Id = $"exit-{kph}-recoverable",
                Drive = (top.Proposal.Drive ?? Drive47(4, 115)) with { Onset = 0, Diagnostic = false } };
            var w = WitnessLine47(lab, g, baseline, start, unrestricted, apex, exit, next, nextExit, next, confirm: false);
            var r = WitnessLine47(lab, g, baseline, start, recoverable, apex, exit, next, nextExit, finish, confirm: false);
            Save(Path.Combine(output, $"{prefix}exit-{kph}-matched.json.gz"), new { top, Start = start.Seed, Diagnostic = w, Recoverable = r }, true);
            return new { Requested = kph, Source = (Trial47?)top, Diagnostic = (Trial47?)w.Trial,
                Recoverable = (Trial47?)r.Trial, SameReachedState = w.Seed == r.Seed };
        }).ToArray();
        Save(Path.Combine(output, prefix + "exit-potential.json"), new { Cases = bins });
    }
}
