using SharedWorldSpeedway;
using System.Text.Json.Serialization;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record SampleRow235(double Time, double Station, double X, double Y, double Kph, double Drive,
        int CommandCursor, double CommandedSteering, double Steering, double SteeringRate, bool RateLimited,
        Vec215 RiderTarget, Vec215 RiderActual, Vec215 RiderMomentum, Vec215 RiderRate,
        [property: JsonPropertyName("FrameVelocity")] Vec215 FrameTranslationProxy,
        Vec215 ActuatorForce, double ActuatorPower, SupportLoads216? Support, LegLoads216? Foot,
        double FrontNormal, double RearNormal, double FrontFx, double FrontFy, double RearFx, double RearFy,
        double FrontSlipAngle, double RearSlipAngle, double RearLongitudinalSlip, double FrontCapacity, double RearCapacity,
        double FrontInwardReserve, double FrontYawBand, double FrontRollBand, Vec215 FrontMoment, Vec215 RearMoment,
        double Heading, double VelocityHeading, double VelocityError, double YawError, double Curvature, double Roll,
        double RollRate, double RollMomentum, double Pitch, double PitchRate, double PitchAngularAcceleration,
        double PitchMomentum, double FrameAndLinkPitchMomentum, double RotorPitchMomentum, double RiderPitchMomentum,
        double EngineTorque, double CrankTorque, double RearRotorTorque, double FrontRotorTorque,
        double Wheelbase, double FrontComArm, double RearComArm, double ComHeight, double AlongAcceleration,
        double BodyLongitudinalAcceleration, double VerticalAcceleration,
        double StaticGeometryLoad, double QuasiStaticTransfer, double VerticalContribution, double ContactHeightContribution,
        double DragContribution, double FootContribution, double TransientPitchContribution, double FrontBalanceError,
        double PitchMoment, double PitchImpulseError, double FrontGap, double RearGap,
        double Outer, double Ground, double SlideWatts, double Energy, double Dt);

    private static SampleRow235[] Profile235(Lab38 lab, Geometry215 g, Flight38 f, int stride) =>
        f.Steps.Select((r, i) => (r, i)).Where(x => x.i % stride == 0 || x.i == f.Steps.Length - 1 ||
            (x.i > 0 && x.r.Before.Next != f.Steps[x.i - 1].Before.Next))
            .Select(x => Sample235(lab, g, x.r, f.Distances[x.i])).ToArray();

    private static object[] PitchIntegrals235(Flight38 flight, State215 fork)
    {
        var axis = new Vec215(-Math.Sin(fork.Pose.Yaw), Math.Cos(fork.Pose.Yaw), 0);
        return new[] { .05, .12, .25, .50, .75, 1, 2 }.Select(horizon =>
        {
            var steps = flight.Steps.Where(x => x.Before.Time >= fork.Time - 1e-10 &&
                x.After.Time <= fork.Time + horizon + 1e-10).ToArray();
            double impulse = steps.Sum(x => x.RollPitchYawMoment.Dot(axis) * x.Plan.Duration);
            var end = steps.LastOrDefault()?.After ?? fork;
            double observed = (end.Angular - fork.Angular).Dot(axis);
            return (object)new { Horizon = horizon, end.Time, TorqueImpulse = impulse, Observed = observed,
                Residual = observed - impulse, FrontNormalImpulse = steps.Sum(x => x.Forces.Front.Normal * x.Plan.Duration),
                RearNormalImpulse = steps.Sum(x => x.Forces.Rear.Normal * x.Plan.Duration) };
        }).ToArray();
    }

    private static SampleRow235 Sample235(Lab38 lab, Geometry215 g, Step215 r, double station)
    {
        var s = r.Midpoint;
        var f = r.Forces;
        var m = g.Motion(s);
        var road = lab.Course.Mark(s, g).Road;
        var forward = new Vec215(Math.Cos(s.Pose.Yaw), Math.Sin(s.Pose.Yaw), 0);
        var pitchAxis = Vec215.Up.Cross(forward);
        var velocity = s.Momentum / g.Base.Mass;
        double speed = velocity.Plane.Norm;
        var direction = speed > 1e-8 ? new Vec215(velocity.X, velocity.Y, 0) / speed : forward;
        var accel = (r.After.Momentum - r.Before.Momentum) / (g.Base.Mass * r.Plan.Duration);
        double xF = f.Front.Patch.Arm.Dot(forward), xR = f.Rear.Patch.Arm.Dot(forward);
        double wheelbase = xF - xR, height = -(f.Front.Patch.Arm.Z + f.Rear.Patch.Arm.Z) * .5;
        var frontMoment = f.Front.Patch.Arm.Cross(f.Front.Force);
        var rearMoment = f.Rear.Patch.Arm.Cross(f.Rear.Force);
        var footMoment = f.LeftFoot is { } foot ? foot.Arm.Cross(foot.Force) : default;
        var footForce = f.LeftFoot?.Force ?? default;
        double dL = (r.After.Angular - r.Before.Angular).Dot(pitchAxis) / r.Plan.Duration;
        double nominalLoad = -xR * g.Base.Mass * Gravity216 / wheelbase;
        double quasi = -g.Base.Mass * accel.Dot(forward) * height / wheelbase;
        double vertical = -xR * g.Base.Mass * accel.Z / wheelbase;
        double uneven = ((f.Front.Patch.Arm.Z + height) * f.Front.Force.Dot(forward) +
            (f.Rear.Patch.Arm.Z + height) * f.Rear.Force.Dot(forward)) / wheelbase;
        double drag = height * f.Drag.Dot(forward) / wheelbase;
        double footTerm = (xR * footForce.Z + height * footForce.Dot(forward) + footMoment.Dot(pitchAxis)) / wheelbase;
        double transient = -dL / wheelbase;
        double residual = f.Front.Normal - (nominalLoad + quasi + vertical + uneven + drag + footTerm + transient);
        var riderL = s.Pose.Apply(s.Rider.Cross(g.Free(s.RiderMomentum)));
        var rotorL = s.Pose.Apply(Vec215.Left * (s.Crank + s.Wheel) + Geometry215.FrontAxle(s.Steer) * s.FrontWheel);
        double contactReserve = Math.Sqrt(Math.Max(0, f.Front.Capacity * f.Front.Capacity - f.Front.Longitudinal * f.Front.Longitudinal))
            - f.Front.Lateral;
        var speedKph = Speed38(s, g);
        double vmax = Steering217.SteeringRateRadiansPerSecond;
        return new(r.After.Time, station, r.After.Center.X, r.After.Center.Y, speedKph, r.Before.Command.Bike.Drive,
            r.Before.Next, r.Before.Command.Bike.SteeringRadians, s.Steer, f.SteerRate, Math.Abs(f.SteerRate) >= vmax - 1e-7,
            r.Before.Command.Target, s.Rider, s.RiderMomentum, m.RiderRate,
            velocity - s.Pose.Apply(m.RiderRate) * g.Base.RiderFraction, f.Rider, r.ActuatorPower, f.PassiveSupport, f.LeftFoot,
            f.Front.Normal, f.Rear.Normal, f.Front.Longitudinal, f.Front.Lateral, f.Rear.Longitudinal, f.Rear.Lateral,
            Slip(f.Front), Slip(f.Rear), f.RearSlip, f.Front.Capacity, f.Rear.Capacity, Math.Max(0, contactReserve),
            f.FrontYawBand, f.FrontRollBand, Moment(frontMoment), Moment(rearMoment),
            s.Pose.Yaw, Heading38(s), Difference38(Heading38(s), road.Heading), Difference38(s.Pose.Yaw, Heading38(s)),
            speed > 1e-8 ? Inward229(g, r) / (speed * speed) : 0, s.Pose.Roll, RollRate36(s, m.BodyRate),
            s.Pose.Body(s.Angular).X, s.Pose.Pitch, m.WorldRate.Dot(pitchAxis), r.AngularAcceleration.Dot(pitchAxis),
            s.Angular.Dot(pitchAxis), (s.Angular - riderL - rotorL).Dot(pitchAxis), rotorL.Dot(pitchAxis), riderL.Dot(pitchAxis),
            f.NetEngineTorque, f.CrankDerivative, f.WheelDerivative, f.FrontResponse.RotorTorqueNm,
            wheelbase, xF, xR, height, accel.Dot(direction), accel.Dot(forward), accel.Z,
            nominalLoad, quasi, vertical, uneven, drag, footTerm, transient, residual, r.RollPitchYawMoment.Dot(pitchAxis),
            (r.After.Angular - r.Before.Angular - r.RollPitchYawMoment * r.Plan.Duration).Norm,
            f.Front.Patch.Gap, f.Rear.Patch.Gap, Outer231(lab, g, r.After), H36Footprint.GroundMargin(g, r.After),
            f.SlideLoss, r.EnergyAfter, r.Plan.Duration);

        static double Slip(Tyre215 t) => Math.Atan2(t.Patch.Velocity.Dot(t.Patch.Side),
            Math.Max(1e-9, Math.Abs(t.Patch.Velocity.Dot(t.Patch.Forward))));
        Vec215 Moment(Vec215 world) => new(s.Pose.Body(world).X, world.Dot(pitchAxis), world.Z);
    }
}
