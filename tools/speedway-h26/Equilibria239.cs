using SharedWorldSpeedway;
using ForceR = SpeedwayHandling.ReducedPlant236.Force;
using StateR = SpeedwayHandling.ReducedPlant236.State;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Trim239(string Variant, int Kph, double Radius, double Residual, double Ground, StateR State,
        double MinGround, double SpeedError, double CurvatureError, double MaxRollDrift, bool Sustainable,
        Arc239 Feedback, Arc239? FreeSixSeconds, ReducedPlant236.Force Balance, Disturbance239[] Disturbances);
    private sealed record Disturbance239(string Name, Arc239 Free, Arc239 Feedback);
    private sealed record Arc239(double AcceptedSeconds, double MinGround, double SpeedError, double CurvatureError,
        double RadialError, double RollRate, double DriveMin, double DriveMax, bool Sustainable, string Digest,
        ArcSample239[] Samples, Activation215[] Commands);
    private sealed record ArcSample239(double Seconds, double Kph, double Curvature, double Roll, double Pitch,
        double RollRate, double RadialError, double Steer, double Drive, double BootNormal, double Ground);

    private static void Equilibria239(Lab38 lab, string output, string? only = null)
    {
        var g = Carrier234(lab);
        var basis = Case238(lab, "held-curve");
        foreach (var variant in Plants239.Where(v => only is null || v.Id == only))
        {
            var model = Plant238(lab, g, variant);
            var results = new List<Trim239>();
            foreach (double radius in new[] { 70d, 52d, 45d, 40d, 35d, 34d, 30d, 25d })
            {
                double[]? prior = null;
                foreach (int kph in new[] { 40, 50, 60, 70, 80, 90 })
                {
                    double speed = kph / 3.6;
                    var template = model.Map(g, basis.Tape.Seed.State, basis.Last);
                    var seat = NominalSupport216.SeatedReference(g, Gravity216);
                    double initialRoll = -Math.Atan2(speed * speed / radius, Gravity216);
                    double wheel = speed / g.Base.Radius;
                    double[] seed = [initialRoll, 0, (.39 * Math.Cos(initialRoll)) + (template.Extra!.Value.Height -
                        .39 * Math.Cos(template.Roll)), .02, g.Base.FrameFront.X / radius, .35, wheel, wheel * lab.Fixture.Ratio,
                        seat.X + .03, seat.Y + .035, seat.Z, .02];
                    var nominal = Solve239(seed, Residual);
                    if (prior is not null)
                    {
                        var warm = (double[])prior.Clone();
                        warm[6] *= kph / (kph - 10d);
                        warm[7] *= kph / (kph - 10d);
                        var continuation = Solve239(warm, Residual);
                        if (Norm239(Residual(continuation)) < Norm239(Residual(nominal))) nominal = continuation;
                    }
                    prior = nominal;
                    var initial = State(nominal);
                    double residual = Norm239(Residual(nominal));
                    double ground = model.Ground239(H36Footprint, initial);
                    double min = ground, errorSpeed = 0, errorCurv = 0, errorRoll = 0;
                    bool sustainable = false;
                    if (residual < .35 && ground > 0)
                    {
                        var current = initial;
                        double elapsed = 0;
                        while (elapsed < 2 - 1e-8)
                        {
                            var step = model.Advance(current, [], .005);
                            if (!double.IsFinite(step.After.Roll + step.After.Velocity.Norm) ||
                                Math.Abs(step.After.Roll) > Geometry215.MaxRoll) break;
                            var clearance = model.Ground239(H36Footprint, step.After);
                            min = Math.Min(min, model.SweptGround239(step, model.Ground239(H36Footprint, current), clearance));
                            errorSpeed = Math.Max(errorSpeed, Math.Abs(step.After.Velocity.Norm - speed));
                            errorCurv = Math.Max(errorCurv, Math.Abs(step.Forces.Curvature - 1 / radius));
                            errorRoll = Math.Max(errorRoll, Math.Abs(step.After.Roll - initial.Roll));
                            if (min <= 0) break;
                            current = step.After;
                            elapsed += step.Seconds;
                        }
                        sustainable = elapsed >= 2 - 1e-8 && errorSpeed <= .6 && errorCurv <= .003 && errorRoll <= .07;
                    }
                    var closed = FollowArc239(model, initial, speed, radius);
                    var disturbances = sustainable || closed.Sustainable
                        ? Perturbations239(model, initial, speed, radius) : [];
                    results.Add(new(variant.Id, kph, radius, residual, ground, initial, min, errorSpeed, errorCurv, errorRoll,
                        sustainable, closed, sustainable ? FollowArc239(model, initial, speed, radius, feedback: false, recordCommands: false) : null,
                        model.Probe238(initial), disturbances));

                    StateR State(double[] t)
                    {
                        var command = Command238(t[4], t[5], new(.03, .035, 0), 0);
                        double lean = t[0];
                        var rider = new Vec215(t[8], t[9], t[10]);
                        var candidate = template with { Time = Math.Max(template.Time, lab.Fixture.Release + 1),
                            Velocity = new(speed * Math.Cos(t[3]), speed * Math.Sin(t[3])), Yaw = 0,
                            YawRate = speed / radius, Roll = lean, RollRate = 0, Pitch = t[1],
                            Steer = command.Bike.SteeringRadians, Engine = t[7], Wheel = t[6], Rider = rider,
                            RiderRate = default, Active = command, Next = 0,
                            Extra = template.Extra!.Value with { Height = t[2], PitchRate = 0, VerticalSpeed = 0, FootExtension = t[11], FootRate = 0 } };
                        return model.MatchSupport239(candidate, t[2]);
                    }

                    double[] Residual(double[] t)
                    {
                        var state = State(t);
                        var sample = model.Advance(state, [], .005);
                        double dt = sample.Seconds;
                        var end = sample.After;
                        var riderAcceleration = (end.RiderRate - state.RiderRate) / dt;
                        var ext = end.Extra!.Value;
                        return [(end.RollRate - state.RollRate) / dt, (end.YawRate - state.YawRate) / dt,
                            ext.PitchRate / dt, ext.VerticalSpeed / dt, sample.Forces.Tangent,
                            (sample.Forces.Curvature - 1 / radius) * speed * speed,
                            (end.Wheel - state.Wheel) / (20 * dt), (end.Engine - state.Engine) / (50 * dt),
                            riderAcceleration.X, riderAcceleration.Y, riderAcceleration.Z, ext.FootRate / (10 * dt)];
                    }
                }
            }
            Save(Path.Combine(output, $"trim-{variant.Id}.json.gz"), results, true);
            Console.WriteLine($"{variant.Id}: {results.Count(x => x.Sustainable)}/{results.Count} open-loop, " +
                $"{results.Count(x => x.Feedback.Sustainable)}/{results.Count} sustained under feedback");
        }
    }

    private static Disturbance239[] Perturbations239(ReducedPlant236 model, StateR trim, double speed, double radius)
    {
        var cases = new (string Name, StateR State)[]
        {
            ("roll+2deg", trim with { Roll = trim.Roll + Math.PI / 90 }),
            ("roll-rate-inward", trim with { RollRate = trim.RollRate - .15 }),
            ("steer+1deg", trim with { Steer = trim.Steer + Math.PI / 180 }),
            ("yaw-rate+0.08", trim with { YawRate = trim.YawRate + .08 }),
            ("drive+0.10", trim with { Active = Command238(trim.Steer, trim.Active.Bike.Drive + .10, trim.Active.Target, trim.Active.LeftFoot) }),
            ("rider-outward-0.02m", trim with { Rider = trim.Rider - Vec215.Left * .02 }),
            ("rear-spin+4pct", trim with { Wheel = trim.Wheel * 1.04 })
        };
        return cases.Select(x => new Disturbance239(x.Name, FollowArc239(model, x.State, speed, radius, feedback: false, recordCommands: false),
            FollowArc239(model, x.State, speed, radius, recordCommands: false))).ToArray();
    }

    private static Arc239 FollowArc239(ReducedPlant236 model, StateR initial, double speed, double radius,
        bool feedback = true, bool recordCommands = true)
    {
        var s = initial;
        var center = s.XY + new Vec214(-s.Velocity.Y, s.Velocity.X) * (radius / speed);
        var tune = new Tune239("circle", speed * 3.6, speed * 3.6, .5, 16, 40, 11, .11, 1.08, .045, 0);
        const double duration = 6, measureFrom = 3;
        var queue = new List<Activation215>();
        var tape = Array.Empty<Activation215>();
        var trace = new List<StateR>();
        var diagnostics = new List<ArcSample239>();
        double[] milestones = [.5, 1, 2, 3, 5, 6];
        int checkpoint = 0;
        ForceR? f = null;
        double min = model.Ground239(H36Footprint, s), errorSpeed = 0, errorCurv = 0, radialError = 0, rate = 0;
        double driveMin = 1, driveMax = 0;
        for (int i = 0; min > 0 && s.Time < initial.Time + duration - 1e-8; i++)
        {
            double request = initial.Time + i * Cadence38;
            var radial = s.XY - center;
            double direction = Math.Atan2(s.Velocity.Y, s.Velocity.X);
            double headingError = Difference38(Math.Atan2(radial.Y, radial.X) + Math.PI / 2, direction);
            double look = Math.Max(9, s.Velocity.Norm * .8);
            double k = 1 / radius + 1.25 * headingError / look + 1.6 * (radial.Norm - radius) / (look * look);
            double ay = Math.Clamp(s.Velocity.Norm * s.Velocity.Norm * k, -5, 13);
            if (feedback)
            {
                var command = BalanceAction239(model, tune, s, f, tape, headingError, ay, speed);
                queue.Add(new(request, request + ReactionSeconds216, command));
                tape = queue.ToArray();
            }
            double end = Math.Min(initial.Time + duration, initial.Time + (i + 1) * Cadence38);
            while (s.Time < end - 1e-9)
            {
                var step = model.Advance(s, tape, Math.Min(.01, end - s.Time));
                if (!double.IsFinite(step.After.Roll + step.After.Velocity.Norm) || Math.Abs(step.After.Roll) > Geometry215.MaxRoll ||
                    Math.Abs(step.After.Pitch) > Geometry215.MaxPitch || step.After.FrontAirSeconds > .18 ||
                    Math.Abs(step.After.Rider.X) > .36 || Math.Abs(step.After.Rider.Y) > .34 || Math.Abs(step.After.Rider.Z - .21) > .30 ||
                    step.After.Extra is { } ext && (ext.FootExtension is < -.14 or > 1.14 || step.Forces.Rotation?.BootGap < -.085))
                    return Result(false);
                var geometry = model.SweptGround239(step, model.Ground239(H36Footprint, s), model.Ground239(H36Footprint, step.After));
                min = Math.Min(min, geometry);
                if (min <= 0) return Result(false);
                s = step.After;
                f = step.Forces;
                trace.Add(s);
                if (checkpoint < milestones.Length && s.Time >= initial.Time + milestones[checkpoint] - 1e-8)
                {
                    diagnostics.Add(new(s.Time - initial.Time, s.Velocity.Norm * 3.6, f.Value.Curvature, s.Roll, s.Pitch, s.RollRate,
                        (s.XY - center).Norm - radius, s.Steer, s.Active.Bike.Drive, f.Value.Rotation?.BootNormal ?? 0, min));
                    checkpoint++;
                }
                if (s.Time < initial.Time + measureFrom) continue;
                errorSpeed = Math.Max(errorSpeed, Math.Abs(s.Velocity.Norm - speed));
                errorCurv = Math.Max(errorCurv, Math.Abs(f.Value.Curvature - 1 / radius));
                radialError = Math.Max(radialError, Math.Abs((s.XY - center).Norm - radius));
                rate = Math.Max(rate, Math.Abs(s.RollRate));
                driveMin = Math.Min(driveMin, s.Active.Bike.Drive);
                driveMax = Math.Max(driveMax, s.Active.Bike.Drive);
            }
        }
        return Result(s.Time >= initial.Time + duration - 1e-8 && errorSpeed <= .65 && errorCurv <= .004 && radialError < 1.5 && rate < .24);

        Arc239 Result(bool qualified) => new(s.Time - initial.Time, min, errorSpeed, errorCurv, radialError, rate,
            driveMax >= driveMin ? driveMin : 0, driveMax, qualified, Hash46(trace), diagnostics.ToArray(), recordCommands ? tape : []);
    }

    private static double Norm239(double[] values) => Math.Sqrt(values.Sum(x => x * x));

    // Damped Gauss-Newton with a pivoted solve in SI units.
    private static double[] Solve239(double[] seed, Func<double[], double[]> residual)
    {
        double[] x = Clamp(seed);
        double damping = .003;
        double[] widths = [.10, .03, .025, .06, .06, .20, 12, 38, .06, .06, .05, .06];
        var at = residual(x);
        for (int iter = 0; iter < 72 && Norm239(at) > .0002; iter++)
        {
            int n = x.Length;
            var jac = new double[n][];
            for (int i = 0; i < n; i++)
            {
                var point = (double[])x.Clone();
                double h = widths[i] * .0125;
                point[i] += h;
                var plus = residual(point);
                point[i] -= 2 * h;
                var minus = residual(point);
                jac[i] = plus.Zip(minus, (p, m) => (p - m) * 40).ToArray();
            }
            var matrix = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++) matrix[i, j] = jac[i].Zip(jac[j], (a, b) => a * b).Sum();
                matrix[i, i] += damping * Math.Max(1, matrix[i, i]);
                matrix[i, n] = -jac[i].Zip(at, (a, b) => a * b).Sum();
            }
            for (int i = 0; i < n; i++)
            {
                int pivot = Enumerable.Range(i, n - i).MaxBy(k => Math.Abs(matrix[k, i]));
                for (int j = i; j <= n; j++) (matrix[pivot, j], matrix[i, j]) = (matrix[i, j], matrix[pivot, j]);
                double scale = matrix[i, i];
                for (int j = i; j <= n; j++) matrix[i, j] /= scale;
                for (int k = 0; k < n; k++)
                {
                    if (k == i) continue;
                    scale = matrix[k, i];
                    for (int j = i; j <= n; j++) matrix[k, j] -= matrix[i, j] * scale;
                }
            }
            var next = Clamp(x.Select((value, i) => value + widths[i] * Math.Clamp(matrix[i, n], -2, 2)).ToArray());
            var trial = residual(next);
            if (Norm239(trial) < Norm239(at))
            {
                (x, at) = (next, trial);
                damping = Math.Max(1e-7, damping * .35);
            }
            else damping = Math.Min(1e7, damping * 8);
        }
        return x;

        static double[] Clamp(double[] v)
        {
            double[] lo = [-.96, -.18, .19, -.44, -.28, 0, 4, 100, -.22, -.22, .05, -.10];
            double[] hi = [.18, .18, .75, .44, .28, 1, 150, 1250, .30, .30, .46, .95];
            return v.Select((value, i) => Math.Clamp(value, lo[i], hi[i])).ToArray();
        }
    }
}
