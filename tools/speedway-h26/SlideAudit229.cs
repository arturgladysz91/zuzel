using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static double Inward229(Geometry215 g, Step215 r)
    {
        var v = r.Midpoint.Momentum.Plane;
        var force = r.Forces.GroundForce + r.Forces.Drag;
        return (v.X * force.Y - v.Y * force.X) / (g.Base.Mass * v.Norm);
    }

    private static double BootWork229(Geometry215 g, Step215 r)
    {
        var s = r.Midpoint;
        return g.Leg is { } leg && r.Forces.LeftFoot is { } foot && foot.Force.Norm > 0
            ? leg.Foot(g, s, g.Motion(s), leg.At(g, s.Leg.Extension)).Velocity.Dot(foot.Force) : 0;
    }

    private static void AuditSlide229(Lab38 lab, Geometry215 g, string output)
    {
        var archives = Recovery229.Take(2).Select(id => Original229(lab, "recovery", id))
            .Append(Original229(lab, "linked", "linked-41")).ToArray();
        double ratio = lab.Fixture.Ratio, efficiency = Engine500Parameters.Default.Efficiency;
        var result = archives.AsParallel().AsOrdered().WithDegreeOfParallelism(3).Select(a =>
        {
            var motion = Replay48(lab, g, a.Tape, schedule: true);
            var f = motion.Motion.Flight;
            var w = a.Trial.Window;
            Step215[] Sector(double begin, double end) => f.Steps.Zip(f.Distances)
                .Where(x => x.Second >= begin && x.Second < end).Select(x => x.First).ToArray();
            var straight = Sector(w.Exit, w.Entry);
            var bend = Sector(w.Entry, w.NextExit);
            int begin = 0, bestBegin = 0, bestEnd = 0;
            double bestSeconds = 0;
            for (int i = 0; i < f.Steps.Length; i++)
            {
                var r = f.Steps[i];
                if (r.Before.Command.Bike.Drive < .35f || Math.Abs(SlipAngle38(r.Midpoint)) < .10 ||
                    Speed38(r.After, g) >= Speed38(r.Before, g) || Inward229(g, r) <= 0)
                {
                    begin = i + 1;
                    continue;
                }
                double seconds = r.After.Time - f.Steps[begin].Before.Time;
                if (seconds <= bestSeconds) continue;
                bestSeconds = seconds;
                bestBegin = begin;
                bestEnd = i + 1;
            }
            var longest = f.Steps[bestBegin..bestEnd];
            var summary = new { a.Tape.Name, a.Trial.Metrics, Window = w, Full = Ledger229(g, f.Steps, ratio, efficiency),
                Straight = Ledger229(g, straight, ratio, efficiency), Bend = Ledger229(g, bend, ratio, efficiency),
                BootContactWorkJ = f.Steps.Sum(r => Duration215(r) * BootWork229(g, r)),
                SlideStart = longest.FirstOrDefault()?.Before.Time, SlideEnd = longest.LastOrDefault()?.After.Time,
                SlideStartStation = longest.Length == 0 ? null : (double?)f.Distances[bestBegin],
                SlideEndStation = longest.Length == 0 ? null : (double?)f.Distances[bestEnd - 1],
                SlideDrive = longest.Length == 0 ? null : (double?)longest.Sum(r => r.Before.Command.Bike.Drive * Duration215(r)) / bestSeconds,
                SustainedPoweredDeceleration = Ledger229(g, longest, ratio, efficiency),
                NetPoweredDeceleration = new[] { .05f, .15f, .35f, .67f, .99f }.Select(Sustained).ToArray(),
                Balance = Balance46(f, g) };
            Save(Path.Combine(output, a.Tape.Name + ".mechanics.json.gz"), new { Summary = summary,
                Drivetrain = Samples229(g, f.Steps, ratio, efficiency), Profile = ProfileLine47(lab, g, motion, 8) }, true);
            return summary;

            object Sustained(float minimumDrive)
            {
                int start = 0, end = 0, first = 0;
                double elapsed = 0;
                for (int i = 0; i < bend.Length; i++)
                {
                    var now = bend[i];
                    if (now.Before.Command.Bike.Drive < minimumDrive || Math.Abs(SlipAngle38(now.Midpoint)) < .10 ||
                        Inward229(g, now) <= 0)
                    {
                        first = i + 1;
                        continue;
                    }
                    for (int j = first; j <= i && now.After.Time - bend[j].Before.Time > elapsed; j++)
                    {
                        if (Speed38(bend[j].Before, g) - Speed38(now.After, g) < .25) continue;
                        elapsed = now.After.Time - bend[j].Before.Time;
                        (start, end) = (j, i + 1);
                        break;
                    }
                }
                var span = bend[start..end];
                return new { MinimumDrive = minimumDrive, Start = span.FirstOrDefault()?.Before.Time,
                    End = span.LastOrDefault()?.After.Time, Work = Ledger229(g, span, ratio, efficiency) };
            }
        }).ToArray();
        Save(Path.Combine(output, "whole-maneuver-energy.json"), result);
    }
}
