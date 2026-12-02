using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Maneuver229(string Name, float Drive, double Countersteer, double Turn,
        double RiderForward, double RiderInward, double Seconds);

    private static void ScreenSlide229(Lab38 lab, Geometry215 g, string output, string[] arguments)
    {
        var source = AsTape48("fast-straight", FastExit48(lab).Diagnostic);
        var approach = Replay48(lab, g, source, schedule: true);
        var reached = HighStates48(lab, g, source, approach).Where(r => r.Name != "straight-130").ToArray();
        var engine = Engine500Parameters.Default;
        double ratio = lab.Fixture.Ratio;
        var track = Horizon47(lab);
        Maneuver229[] modes =
        [
            new("A-hold", 0, 0, 0, 0, 0, .90), new("A-neutral", 0, 0, 0, 0, 0, 1.26),
            new("B-gentle", 0, -.010, .020, .025, .02, 1.26), new("B-progressive", 0, -.020, .039, .035, .035, 1.26),
            new("C-shallow", .28f, -.018, .035, .030, .028, 1.26), new("C-early", .40f, -.032, .052, .050, .045, 1.26),
            new("D-shallow", .67f, -.021, .034, .047, .032, 1.26), new("D-early", .80f, -.033, .048, .060, .048, 1.26),
            new("E-shallow", 1, -.019, .031, .057, .025, 1.26), new("E-early", 1, -.030, .043, .070, .042, 1.26)
        ];
        var cases = (from r in reached from m in modes where arguments.Length == 0 || arguments.Contains(r.Name) select (r, m))
            .AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(pair =>
        {
            var (r, m) = pair;
            var start = r.Start;
            var initial = start.Seed.State;
            var prior = start.Queue[^1].Command;
            string id = r.Name + "-" + m.Name;
            var clock = End229(start.Clock, initial.Time + m.Seconds);
            var commands = Enumerable.Range(0, (int)Math.Round(m.Seconds / Cadence38)).Select(i =>
            {
                double requested = initial.Time + i * Cadence38;
                double target = m.Name == "A-neutral" ? 0 : prior.Bike.SteeringRadians +
                    (i < 3 ? m.Countersteer * Smooth37((i + 1) / 3d) : m.Turn * Smooth37((i - 2) / 8d));
                var rider = prior.Target + new Vec215(m.RiderForward, m.RiderInward, -.007 * (m.Turn > 0 ? 1 : 0)) * Smooth37(i / 7d);
                var command = prior with { Bike = new((float)Steering39(target), m.Drive), Target = new(
                    Math.Clamp(rider.X, -Command215.MaximumForwardTarget, Command215.MaximumForwardTarget),
                    Math.Clamp(rider.Y, -Command215.MaximumLateralTarget, Command215.MaximumLateralTarget), rider.Z) };
                return new Activation215(requested, requested + ReactionSeconds216, command);
            }).ToArray();
            Activation215[] tape = [.. start.Queue, .. commands];
            var input = new ReferenceTape46(id, start.Seed, tape, clock.RawEnd!.Value, null, "Matched reached straight and FIFO");
            var run = ReplayCanonical46(lab, g, input, clock);
            var f = run.Motion.Flight;
            var rows = f.Steps.Where(s => s.Before.Time >= commands[0].Time - ReviewTolerance46).ToArray();
            var authority = Envelope229(lab, g, start, track.Next);
            var result = new
            {
                Id = id, Approach = r.Name, r.SpeedKph, Maneuver = m, SeedStation = start.Seed.Distance,
                Authority = authority, End = f.Final.Distance, f.Boundary, f.Ground, f.Stop,
                FinishedWindow = f.Final.State.Time >= clock.RawEnd - ReviewTolerance46,
                BeforeActivation = Ledger229(g, f.Steps.Take(f.Steps.Length - rows.Length).ToArray(), ratio, engine.Efficiency),
                AfterActivation = Ledger229(g, rows, ratio, engine.Efficiency),
                First250Ms = Ledger229(g, rows.Where(s => s.After.Time <= commands[0].Time + .25).ToArray(), ratio, engine.Efficiency),
                AchievedPeakKph = f.Steps.Length == 0 ? r.SpeedKph : f.Steps.Max(s => Speed38(s.After, g)),
                Rejected = DescribeRejection45(g, run.Rejected)
            };
            Save(Path.Combine(output, id + ".tape.json.gz"), Capture229(lab, g, id, clock, run), true);
            Save(Path.Combine(output, id + ".measurements.json.gz"), new { Result = result,
                Profile = ProfileLine47(lab, g, run, 8), Drivetrain = Samples229(g, f.Steps, ratio, engine.Efficiency) }, true);
            return result;
        }).ToArray();
        Save(Path.Combine(output, "screen.json"), cases);
        var coast = cases.Where(x => x.Maneuver.Name == "A-hold").ToArray();
        var convergence = coast.Select(c =>
        {
            var t = Read199<Tape48>(Path.Combine(output, c.Id + ".tape.json.gz"));
            return new { c.Id, Meshes = new[] { t.Clock.StepTicks, t.Clock.StepTicks / 2, t.Clock.StepTicks / 4 }.Select(step =>
            {
                var clock = t.Clock with { StepTicks = step };
                var run = Replay48(lab, g, t with { Clock = clock }, enforce: false);
                var f = run.Motion.Flight;
                return new { StepMs = 1000 * Clock46.Seconds(step), f.Final.Distance, Speed = Speed38(f.Final.State, g),
                    f.Stop, f.Ground, f.Boundary, Balance = Balance46(f, g) };
            }).ToArray() };
        }).ToArray();
        Save(Path.Combine(output, "convergence.json"), convergence);
    }

    private static object Envelope229(Lab38 lab, Geometry215 g, Start47 start, double entry)
    {
        var s = start.Seed.State;
        var road = lab.Course.Mark(s, g).Road;
        var forces = start.Last!;
        var authority = ProjectForce42(g, s, forces);
        double speed = Speed38(s, g) / 3.6;
        double remain = Math.Max(0, entry - start.Seed.Distance - ReactionSeconds216 * speed);
        double headingError = Difference38(Heading38(s), road.Heading);
        double yawCorrection = -headingError / Math.Max(1, remain);
        return new
        {
            VelocityHeading = Heading38(s), TrackHeading = road.Heading, HeadingError = headingError, road.OffsetMeters,
            SweptFootprintRoom = H36Footprint.Clearance(lab.Track, g, s, true), HardPartRoom = H36Footprint.GroundMargin(g, s),
            Front = forces.Front.Normal, Rear = forces.Rear.Normal, forces.Front.Utilization, RearUse = forces.Rear.Utilization,
            Authority = authority, ActualVelocityCurvature = authority.CurrentInward / (speed * speed),
            InstantaneousEstimatedInwardCurvature = authority.MaximumInward / (speed * speed),
            BeyondDelayMeters = remain, HeadingCorrectionPerMeter = yawCorrection,
            RollRate = RollRate36(s, g.Motion(s).BodyRate), RearSlip = forces.RearSlip, s.RiderMomentum,
            Active = s.Command, Pending = start.Queue.Skip(s.Next).ToArray()
        };
    }
}
