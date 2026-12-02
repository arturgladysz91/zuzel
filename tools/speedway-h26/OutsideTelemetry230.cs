using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record LineSample230(double Station, double Time, double X, double Y, double Kph, float Drive,
        double FractionOfWidth, double TrackWidth, double CentreOuterMeters, double FootprintOuterAlongNormal,
        double Heading, double VelocityHeading, double HeadingVsVelocity, double RoadHeading, double Roll, double RollRate,
        double Curvature, double? Radius, double RearSlipAngle, double FrontFx, double FrontFy, double RearFx, double RearFy,
        double FrontNormal, double RearNormal, double FrontSlipWatts, double RearLongitudinalWatts, double RearLateralWatts,
        double TangentialAcceleration, double InwardAcceleration, double Steering, Vec215 RiderTarget);

    private sealed record Summary230(LineSample230? Preparation, LineSample230? DriveReduction, LineSample230? Entry,
        LineSample230? Exit, double? MinStraightOuter, double? MaxStraightFraction, double? MaxPreTurnInFraction,
        double? TimeWithinTarget, double? MaxAbsBendCurvature, double? MinBendRadius,
        double? MeanAbsBendHeadingVsVelocity, double? MeanAbsRearSlip, double BendTyreLossJ, double BendLateralLossJ,
        double StraightTyreLossJ, double StraightFullDriveSeconds, double WholeFullDriveSeconds,
        double TimeAbove100, double TimeAbove110, double TimeAbove120, double? FirstPostExitAccelerationAt,
        double? PostExit22Kph, double? XYLength);

    private static Trial230 OutsideReceipt230(Lab38 lab, Geometry215 g, string id, Plan230? plan, Checkpoint38 root,
        Checkpoint38 fork, Window48 first, Window48? next, ClockPlan46 clock, CanonicalRun46 run, string output)
    {
        var f = run.Motion.Flight;
        var ann = Observe48(g, run, first);
        var following = next is null ? null : Observe48(g, run, next);
        var straight = f.Steps.Zip(f.Distances).Where(x => x.Second >= first.Exit && x.Second < first.Entry).ToArray();
        var bend = f.Steps.Zip(f.Distances).Where(x => x.Second >= first.Entry && x.Second <= first.NextExit).ToArray();
        var post = f.Steps.Zip(f.Distances).Where(x => x.Second > first.NextExit && x.Second <= first.Finish).ToArray();
        var profile = f.Steps.Zip(f.Distances).Where((_, i) => i % 12 == 0 || i == f.Steps.Length - 1)
            .Select(x => Sample(x.First, x.Second)).ToArray();
        var straightSamples = profile.Where(r => r.Station >= first.Exit && r.Station < first.Entry).ToArray();
        var preparation = straightSamples.Select((row, i) => (row, i)).FirstOrDefault(x =>
            x.i + 2 < straightSamples.Length && x.row.Station >= first.Exit + 5 &&
            straightSamples.Skip(x.i).Take(3).All(r => Difference38(r.VelocityHeading, r.RoadHeading) >= .025)).row;
        double peakDrive = 0;
        LineSample230? reduce = null;
        foreach (var (step, station) in straight)
        {
            peakDrive = Math.Max(peakDrive, step.Before.Command.Bike.Drive);
            if (peakDrive < .24 || peakDrive - step.Before.Command.Bike.Drive < .12) continue;
            reduce = Sample(step, station);
            break;
        }
        double sum(IEnumerable<Step215> steps, Func<Step215, double> value) => steps.Sum(r => Duration215(r) * value(r));
        double? average((Step215 First, double Second)[] sector, Func<Step215, double> value) =>
            sector.Length == 0 ? null : sum(sector.Select(x => x.First), value) / sector.Sum(x => Duration215(x.First));
        LineSample230? Mark(double target) => f.Final.Distance < target || f.Steps.Length == 0 ? null :
            Sample(f.Steps[Index43(f.Distances, target)], f.Distances[Index43(f.Distances, target)]);
        var envelope = straightSamples.Where(r => preparation is null || r.Station <= preparation.Station).ToArray();
        double? maxCurvature = bend.Length == 0 ? null : bend.Max(x => Math.Abs(Curvature(x.First)));
        var postAccel = post.FirstOrDefault(x => Along(x.First) > .15 && x.First.Before.Command.Bike.Drive > .25f);
        var book = new Summary230(preparation, reduce, Mark(first.Entry), Mark(first.NextExit),
            straightSamples.Length == 0 ? null : straightSamples.Min(r => r.CentreOuterMeters),
            straightSamples.Length == 0 ? null : straightSamples.Max(r => r.FractionOfWidth),
            envelope.Length == 0 ? null : envelope.Max(r => r.FractionOfWidth),
            plan?.Fraction is { } fraction ? sum(straight.Select(x => x.First), r =>
                WidthPosition(r.After).Fraction >= fraction - .015 ? 1 : 0) : null,
            maxCurvature, maxCurvature > 1e-8 ? 1 / maxCurvature : null,
            average(bend, r => Math.Abs(SlipAngle38(r.Midpoint))), average(bend, r => Math.Abs(RearSlipAngle(r.Forces.Rear.Patch))),
            sum(bend.Select(x => x.First), TyreLoss), sum(bend.Select(x => x.First), LateralLoss),
            sum(straight.Select(x => x.First), TyreLoss), sum(straight.Select(x => x.First), IsFull), sum(f.Steps, IsFull),
            TimeAbove(100), TimeAbove(110), TimeAbove(120), postAccel.First is null ? null : postAccel.Second,
            Mark(first.Finish)?.Kph, f.Steps.Sum(r => (r.After.Center - r.Before.Center).Plane.Norm));
        var result = new Trial230(plan, id, root, fork, ann, following, book, run.ControllerCpu, run.IntegrationCpu,
            ControllerStop46(run).HasValue, DescribeRejection45(g, run.Rejected));
        Save(Path.Combine(output, id + ".json.gz"), new { Result = result, First = first, Following = next,
            Tape = Capture229(lab, g, id, clock, run), Profile = profile, Balance = Balance46(f, g),
            StraightEnergy = Ledger229(g, straight.Select(x => x.First).ToArray(), lab.Fixture.Ratio, Engine500Parameters.Default.Efficiency),
            BendEnergy = Ledger229(g, bend.Select(x => x.First).ToArray(), lab.Fixture.Ratio, Engine500Parameters.Default.Efficiency),
            run.Decisions }, true);
        Console.WriteLine($"{id}: {f.Final.Distance:F2} m {ann.PeakKph:F2} km/h {f.Stop}");
        return result;

        double TimeAbove(double speed) => sum(straight.Select(x => x.First), r => Speed38(r.Midpoint, g) >= speed ? 1 : 0);
        double IsFull(Step215 r) => r.Before.Command.Bike.Drive >= .999f ? 1 : 0;
        double Along(Step215 r) => (Speed38(r.After, g) - Speed38(r.Before, g)) / (3.6 * Duration215(r));
        double Curvature(Step215 r) => Inward229(g, r) / Math.Max(1e-8, Math.Pow(r.Midpoint.Momentum.Plane.Norm / g.Base.Mass, 2));
        double RearSlipAngle(Patch215 patch) => Math.Atan2(patch.Velocity.Dot(patch.Side), patch.Velocity.Dot(patch.Forward));
        double FrontLoss(Step215 r) => g.FrontContact.Enabled ? r.Forces.FrontResponse.ContactLossWatts :
            -r.Forces.Front.Force.Plane.Dot(r.Forces.Front.Patch.Velocity.Plane);
        double LateralLoss(Step215 r) => -r.Forces.Front.Lateral * r.Forces.Front.Patch.Velocity.Dot(r.Forces.Front.Patch.Side) -
            r.Forces.Rear.Lateral * r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Side);
        double TyreLoss(Step215 r) => FrontLoss(r) - r.Forces.Rear.Lateral *
            r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Side) + r.Forces.Rear.Longitudinal * RearSlip229(g, r);
        (double Width, double Fraction, double Outer, double Heading) WidthPosition(State215 s)
        {
            var road = lab.Course.Mark(s, g).Road;
            double width = Frame.PhysicalWidthMeters(road);
            return (width, (road.OffsetMeters + 1) / width, width - road.OffsetMeters - 1, road.Heading);
        }
        LineSample230 Sample(Step215 r, double station)
        {
            var s = r.After;
            var m = g.Motion(s);
            var road = WidthPosition(s);
            double yaw = s.Pose.Yaw, direction = Heading38(s), curvature = Curvature(r);
            double rearLateral = -r.Forces.Rear.Lateral * r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Side);
            return new(station, s.Time, s.Center.X, s.Center.Y, Speed38(s, g), r.Before.Command.Bike.Drive,
                road.Fraction, road.Width, road.Outer, road.Outer - OutwardExtent230(g, s, road.Heading), yaw, direction,
                Difference38(yaw, direction), road.Heading, s.Pose.Roll, RollRate36(s, m.BodyRate), curvature,
                Math.Abs(curvature) > 1e-7 ? 1 / Math.Abs(curvature) : null, RearSlipAngle(r.Forces.Rear.Patch),
                r.Forces.Front.Longitudinal, r.Forces.Front.Lateral, r.Forces.Rear.Longitudinal, r.Forces.Rear.Lateral,
                r.Forces.Front.Normal, r.Forces.Rear.Normal, FrontLoss(r), r.Forces.Rear.Longitudinal * RearSlip229(g, r), rearLateral,
                Along(r), Inward229(g, r), s.Steer, r.Before.Command.Target);
        }
    }
}
