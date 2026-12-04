namespace SpeedwayHandling;

/// <summary>ZYX kinematics for the repository's positive nose-up pitch and body-forward roll.</summary>
internal static class RollDynamics237
{
    internal readonly record struct Rates(double Roll, double Pitch, double Yaw);
    internal readonly record struct RotationalTerms(Vec215 External, Vec215 BasisMotion, Vec215 CarrierTransport,
        Vec215 RiderMotion, Vec215 RearGyro, Vec215 CrankGyro, Vec215 RotorAcceleration, Vec215 Passive,
        double RollInertia, double CrossInertia, double YawInertia, double RollAcceleration, double YawAcceleration);

    internal static Rates FromWorld(double yaw, double pitch, Vec215 omega)
    {
        var (s, c) = Math.SinCos(yaw);
        double roll = (omega.X * c + omega.Y * s) / Math.Cos(pitch);
        return new(roll, omega.X * s - omega.Y * c, omega.Z - Math.Sin(pitch) * roll);
    }

    internal static Vec215 ToWorld(double yaw, double pitch, Rates rates)
    {
        var (s, c) = Math.SinCos(yaw);
        double projected = Math.Cos(pitch) * rates.Roll;
        return new(c * projected + s * rates.Pitch, s * projected - c * rates.Pitch,
            rates.Yaw + Math.Sin(pitch) * rates.Roll);
    }

    internal static RotationalTerms Coupled(Geometry215 model, State215 shell, Kinematics215 m,
        double yawRate, double rollRate, double pitchRate, double pitchAccel,
        double wheel, double engine, double wheelAccel, double engineAccel,
        Vec215 riderAccel, Vec215 external, double damping, bool rearGyro = true, bool crankGyro = true, bool crossInertia = true)
    {
        var pose = shell.Pose;
        var bodyRate = m.BodyRate;
        var inertia = model.Central;
        var r = shell.Rider;
        var v = m.RiderRate;
        double mu = model.Base.ReducedMass;
        double iw = model.Base.WheelInertia, ic = model.Base.CrankInertia;
        var forward = pose.Apply(Vec215.Forward);
        var (sinYaw, cosYaw) = Math.SinCos(pose.Yaw);
        var pitchAxis = new Vec215(sinYaw, -cosYaw, 0);
        var rollAxisBody = Vec215.Forward;
        var yawAxisBody = pose.Body(Vec215.Up);
        var pitchBiasWorld = pitchAxis * pitchAccel + Vec215.Up.Cross(pitchAxis) * (yawRate * pitchRate);
        var basisBiasBody = pose.Body(m.WorldRate.Cross(forward) * rollRate + pitchBiasWorld);

        Vec215 Diagonal(Vec215 x) => new(inertia.X * x.X, inertia.Y * x.Y, inertia.Z * x.Z);
        Vec215 Effective(Vec215 x) => Diagonal(x) + r.Cross(x.Cross(r)) * mu + Vec215.Left * ((iw + ic) * x.Y);
        var riderVelocity = v + bodyRate.Cross(r);
        var centralMomentum = Diagonal(bodyRate) + r.Cross(riderVelocity) * mu;
        var transport = bodyRate.Cross(centralMomentum);
        var rider = (v.Cross(riderVelocity) + r.Cross(riderAccel + bodyRate.Cross(v))) * mu;
        var rear = rearGyro ? bodyRate.Cross(Vec215.Left * (iw * (wheel + bodyRate.Y))) : default;
        var crank = crankGyro ? bodyRate.Cross(Vec215.Left * (ic * (engine + bodyRate.Y))) : default;
        var axle = Vec215.Left * (iw * wheelAccel + ic * engineAccel);
        var passive = rollAxisBody * (-damping * rollRate);
        var basis = Effective(basisBiasBody);
        var load = pose.Body(external);
        var rhs = load + passive - basis - transport - rider - rear - crank - axle;
        var colA = Effective(rollAxisBody);
        var colB = Effective(yawAxisBody);
        double aa = colA.Dot(rollAxisBody), ab = crossInertia ? colA.Dot(yawAxisBody) : 0, bb = colB.Dot(yawAxisBody);
        double determinant = aa * bb - ab * ab;
        if (!(determinant > 1e-8)) throw new InvalidOperationException("Reduced roll/yaw inertia is singular.");
        double q1 = rhs.Dot(rollAxisBody), q2 = rhs.Dot(yawAxisBody);
        return new(load, basis, transport, rider, rear, crank, axle, passive, aa, ab, bb,
            (bb * q1 - ab * q2) / determinant, (aa * q2 - ab * q1) / determinant);
    }
}
