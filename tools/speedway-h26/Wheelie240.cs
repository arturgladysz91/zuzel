using System.Globalization;
using SharedWorldSpeedway;
using StateR = SpeedwayHandling.ReducedPlant236.State;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Lift240(double Time, double Pitch, double PitchRate, double Height, double HeaveRate,
        double FrontGap, double RearGap, double FrontN, double RearN, double Air, double Clearance,
        Vec215 Angular, Vec215 Rider, double Drive);
    private sealed record Landing240(bool Valid, double ForecastAccepted, double PeakPitch, double PeakGap,
        double MinimumRear, double Ground, string Stop);

    private static void Wheelie240(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var source = Case238(lab, "standing-full-launch");
        var c = Replay238(lab, g, source);
        var variant = Plants239.Single(v => v.Id == "coupled-three-axis") with { GroundSweep239 = true };
        var model = Plant238(lab, g, variant);
        var start = Start238(source);
        var s0 = model.Map(g, start.Seed.State, source.Last);
        double until = s0.Time + source.Seconds;
        var full = source.Tape.Tape;
        var exact = c.Motion.Flight.Steps.Select(r =>
        {
            var s = r.After;
            var rates = RollDynamics237.FromWorld(s.Pose.Yaw, s.Pose.Pitch, g.Motion(s).WorldRate);
            return new Lift240(s.Time, s.Pose.Pitch, rates.Pitch, s.Center.Z, s.Momentum.Z / g.Base.Mass,
                r.Forces.Front.Patch.Gap, r.Forces.Rear.Patch.Gap, r.Forces.Front.Normal, r.Forces.Rear.Normal, 0,
                H36Footprint.GroundMargin(g, s), s.Angular, s.Rider, s.Command.Bike.Drive);
        }).ToArray();
        foreach (var mesh in Meshes238)
        {
            var tests = new List<object>();
            SaveArm("strict-full", full, false);
            SaveArm("bounded-full", full, true);
            foreach (double request in new[] { .30, .36, .42, .48 })
                foreach (double drive in new[] { .22, .44, .64, .86, 1d })
                {
                    double when = s0.Time + request;
                    var tape = full.Where(x => x.Requested < when - 1e-10).Concat(
                        Enumerable.Range(0, 9).Select(i =>
                        {
                            double t = when + i * Cadence38;
                            double v = i <= 3 ? drive : Math.Min(.82, drive + .065 * (i - 3));
                            return new Activation215(t, t + ReactionSeconds216, Command238(0, v, new(.15, 0, -.024), 0));
                        })).ToArray();
                    SaveArm(FormattableString.Invariant($"recover-{request:F2}-{drive:F2}"), tape, true);
                }
            Save(Path.Combine(output, FormattableString.Invariant($"wheelie-{mesh:F3}.json.gz")),
                new { Mesh = mesh, Source = source.Tape, Exact = exact, Cases = tests }, true);

            void SaveArm(string label, Activation215[] tape, bool assess)
            {
                var history = new List<Lift240>();
                var review = new List<object>();
                bool Pass(ReducedPlant236.Step attempted, Activation215[] issued)
                {
                    var q = LandingProof240(model, attempted.After, IssuedAt(issued, attempted.Before.Time), g.Base.Mass);
                    review.Add(new { attempted.After.Time, attempted.After.FrontAirSeconds, Landing = q });
                    return q.Valid;
                }
                var run = RunReduced236(lab, model, s0, start.Seed.Distance, tape, mesh, until, null,
                    support240: assess ? Pass : null, observed240: row => history.Add(Lift(row)));
                var replay = RunReduced236(lab, model, s0, start.Seed.Distance, run.Commands, mesh, until, null,
                    support240: assess ? (step, issued) => LandingProof240(model, step.After, IssuedAt(issued, step.Before.Time), g.Base.Mass).Valid : null);
                if (replay.Digest != run.Digest || replay.Stop != run.Stop)
                    throw new InvalidDataException("Wheel lift comparison command-only replay drift.");
                tests.Add(new { Id = label, AssessedLanding = assess, run.Stop, run.Digest, Terminal = run.End.Time - s0.Time,
                    Across = run.End.Velocity.Norm * 3.6, run.MinimumGround, run.MinimumBoundary,
                    Evidence = history, Forecasts = review, run.Commands, CommandOnly = true });
                if (label.EndsWith("full", StringComparison.Ordinal))
                    Console.WriteLine(FormattableString.Invariant($"{label} {mesh:F3}: {run.Stop} at {run.End.Time - s0.Time:F3}s"));
            }
        }

        static Activation215[] IssuedAt(Activation215[] tape, double time) =>
            tape.TakeWhile(command => command.Requested <= time + 1e-10).ToArray();

        Lift240 Lift(ReducedPlant236.Step step)
        {
            var s = step.After;
            var k = model.ContactSnapshot(s);
            var e = s.Extra!.Value;
            return new(s.Time, s.Pitch, e.PitchRate, e.Height, e.VerticalSpeed,
                k.Front.Gap, k.Rear.Gap, step.Forces.FrontN, step.Forces.RearN, s.FrontAirSeconds,
                model.Ground239(H36Footprint, s), model.Angular239(s), s.Rider, step.Before.Active.Bike.Drive);
        }
    }

    private static Landing240 LandingProof240(ReducedPlant236 model, StateR initial, Activation215[] tape, double mass)
    {
        const double maxAdditionalAirSeconds = .28, maxTotalAirSeconds = .39, maxFrontGapMeters = .090;
        const double maxPitchRadians = .115, maxPitchRateRadiansPerSecond = .65, minGroundMeters = .065;
        var s = initial;
        var p = model.ContactSnapshot(s);
        double g = model.Ground239(H36Footprint, s), rear = double.PositiveInfinity;
        double maxPitch = s.Pitch, maxGap = p.Front.Gap, contactTime = 0;
        double end = s.Time + maxAdditionalAirSeconds;
        while (s.Time < end - 1e-9)
        {
            if (maxPitch > maxPitchRadians || maxGap > maxFrontGapMeters || g < minGroundMeters ||
                Math.Abs(s.Roll) > .22 || Math.Abs(s.Extra?.PitchRate ?? 0) > maxPitchRateRadiansPerSecond ||
                s.FrontAirSeconds > maxTotalAirSeconds || p.Rear.Gap >= 0)
                return Result(false, "orientation, lift or clearance envelope");
            var step = model.Advance(s, tape, Math.Min(.005, end - s.Time));
            double next = model.Ground239(H36Footprint, step.After);
            g = Math.Min(g, model.SweptGround239(step, model.Ground239(H36Footprint, s), next));
            s = step.After;
            p = model.ContactSnapshot(s);
            maxPitch = Math.Max(maxPitch, s.Pitch);
            maxGap = Math.Max(maxGap, p.Front.Gap);
            rear = Math.Min(rear, step.Forces.RearN);
            if (step.Forces.RearN < .20 * mass * Gravity216) return Result(false, "rear support");
            contactTime = step.Forces.FrontN >= .06 * mass * Gravity216 && p.Front.Gap < 0
                ? contactTime + step.Seconds : 0;
            if (contactTime >= .024 && g >= minGroundMeters) return Result(true, "verified contact recovery");
        }
        return Result(false, "insufficient time to verified landing");

        Landing240 Result(bool valid, string stop) => new(valid, s.Time - initial.Time, maxPitch, maxGap,
            double.IsFinite(rear) ? rear : 0, g, stop);
    }
}
