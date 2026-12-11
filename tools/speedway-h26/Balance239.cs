namespace SpeedwayHandling;

/// <summary>Compact angular momentum balance with a free three-coordinate rider.</summary>
internal static class Balance239
{
    internal readonly record struct Response(Vec215 Acceleration, Vec215 RiderAcceleration, Vec215 RiderMomentumDerivative,
        Vec215 AngularResidual, Vec215 External, Vec215 CarrierTransport, Vec215 RiderTransport, Vec215 RotorTransport,
        Vec215 BasisTransport);

    internal static Response Solve(Geometry215 model, State215 shell, Kinematics215 m,
        RollDynamics237.Rates rates, double wheel, double engine, double wheelAccel, double engineAccel,
        Vec215 riderForces, Vec215 external, double pitchCompliance, double rollDamping, bool freeRider)
    {
        var pose = shell.Pose;
        var r = shell.Rider;
        var v = m.RiderRate;
        var w = m.BodyRate;
        double mu = model.Base.ReducedMass;
        double iw = model.Base.WheelInertia, ic = model.Base.CrankInertia;
        var inertia = model.Central + Vec215.Left * (iw + ic);
        var (sy, cy) = Math.SinCos(pose.Yaw);
        var pitchWorld = new Vec215(sy, -cy, 0);
        var x = Vec215.Forward;
        var y = pose.Body(pitchWorld);
        var z = pose.Body(Vec215.Up);
        var axisBias = pose.Body(m.WorldRate.Cross(pose.Apply(x)) * rates.Roll +
            Vec215.Up.Cross(pitchWorld) * (rates.Yaw * rates.Pitch));

        Vec215 Locked(Vec215 q) => Multiply(inertia, q) + (freeRider ? default : r.Cross(q.Cross(r)) * mu);
        var p = (v + w.Cross(r)) * mu;
        var pdot = riderForces - w.Cross(p);
        var body = Multiply(model.Central, w);
        var rotorMomentum = Vec215.Left * (iw * (wheel + w.Y) + ic * (engine + w.Y));
        var transport = w.Cross(body + r.Cross(p));
        var rotor = w.Cross(rotorMomentum) + Vec215.Left * (iw * wheelAccel + ic * engineAccel);
        var rider = v.Cross(p) + r.Cross(freeRider ? pdot : (riderForces + w.Cross(v)) * mu);
        var basis = Locked(axisBias);
        var load = pose.Body(external) - x * (rollDamping * rates.Roll);
        var rhs = load - transport - rotor - rider - basis;
        var colX = Locked(x);
        var colY = Locked(y);
        var colZ = Locked(z);
        double xx = colX.Dot(x), xy = colX.Dot(y), xz = colX.Dot(z);
        double yy = colY.Dot(y) + pitchCompliance, yz = colY.Dot(z), zz = colZ.Dot(z);
        double l21 = xy / xx, l31 = xz / xx, d2 = yy - l21 * xy;
        double off = yz - l31 * xy, l32 = off / d2, d3 = zz - l31 * xz - l32 * off;
        if (!(d3 > 0 && d2 > 0 && xx > 0)) throw new InvalidOperationException("Coupled angular inertia is singular.");
        var q = new Vec215(rhs.Dot(x), rhs.Dot(y), rhs.Dot(z));
        double t2 = q.Y - l21 * q.X;
        double yaw = (q.Z - l31 * q.X - l32 * t2) / d3;
        double pitch = t2 / d2 - l32 * yaw;
        double roll = q.X / xx - l21 * pitch - l31 * yaw;
        var result = new Vec215(roll, pitch, yaw);
        var alpha = x * roll + y * pitch + z * yaw + axisBias;
        var riderAcceleration = freeRider ? pdot / mu - alpha.Cross(r) - w.Cross(v) : riderForces;
        var residual = new Vec215(xx * roll + xy * pitch + xz * yaw,
            xy * roll + yy * pitch + yz * yaw, xz * roll + yz * pitch + zz * yaw) - q;
        return new(result, riderAcceleration, pdot, residual, load, transport, rider, rotor, basis);
    }

    private static Vec215 Multiply(Vec215 a, Vec215 b) => new(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
}
