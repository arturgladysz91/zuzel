using CoreSim;
using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;
using System.Text.Json.Serialization;

namespace SpeedwayHandling;

/// <summary>Planar two-contact motorcycle with dynamic roll, rotor speeds and effective rider and pitch coordinates.</summary>
internal sealed class ReducedPlant236
{
    internal sealed record Parameters(double Friction, double GearRatio, double LoadExponent = .04,
        double SoilShare = 0, double LoadTimeSeconds = .035, double PitchTimeSeconds = .060,
        double RollDamping = 13, double RiderSpring = 3200, double RiderDamper = 620,
        double ClutchMaxNm = 75, double SteeringRate = 2.5, double UnbracedForeAft = .28, double UnbracedLateral = .16);
    internal sealed record Variant237(string Id, bool Coupled = false, bool Heave = false, bool Boot = false,
        bool RearGyro = true, bool CrankGyro = true, bool CrossInertia = true,
        LoadResponse238 Load = LoadResponse238.Legacy, double FrontLoadSeconds = .035, double RearLoadSeconds = .035,
        BootFriction238 FootFriction = BootFriction238.Full, bool SharedGeometry = false, bool Diagnostics238 = false,
        bool CoupledPitch239 = false, bool FreeRider239 = false, bool Pads239 = false, bool GroundSweep239 = false)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Reduction241? Game { get; init; }
    }
    internal enum Shoe241 { Existing, Disabled, Effective, Longitudinal }
    internal sealed record Reduction241(Shoe241 Shoe, bool FixedHeight, double Grip = 1, bool Soft = false);
    private bool Effective241 => variant?.Game?.Shoe is Shoe241.Effective or Shoe241.Longitudinal;
    internal static double Stroke241(double extension, double request, double load, double jac, double dt)
    {
        // Overdamped massless stroke. Cap speed in metres/s and limit travel before integration.
        const double maxSpeed = 1.0, stiffness = 460, resistance = 88;
        double rate = Math.Clamp((stiffness * (request - extension) + load) / resistance,
            -maxSpeed, maxSpeed) / jac;
        return Math.Clamp(rate, Math.Min(0, -extension / dt), Math.Max(0, (1 - extension) / dt));
    }
    internal enum LoadResponse238 { Legacy, SeparateAxles, DynamicPitch, DynamicPitchAndHeave }
    internal enum BootFriction238 { Full, NormalOnly, AlongOnly, AcrossOnly }
    internal readonly record struct Extra237(double PitchRate, double Height, double VerticalSpeed, double HeightBias,
        double FootExtension, double FootRate)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? RearSupport { get; init; }
    }
    internal readonly record struct State(double Time, Vec214 XY, Vec214 Velocity, double Yaw, double YawRate,
        double Roll, double RollRate, double Steer, double Wheel, double Engine, Vec215 Rider, Vec215 RiderRate,
        double FrontLoad, double Pitch, double Ax, double FrontAirSeconds, Command215 Active, int Next)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Extra237? Extra { get; init; }
    }
    internal sealed record Audit237(Vec215 FrontArm, Vec215 RearArm, Vec215 FrontPatchVelocity, Vec215 RearPatchVelocity,
        double FrontGap, double RearGap, Vec215 FrontSide, Vec215 RearSide, Vec215 Vertical, Vec215 FootMoment,
        Vec215 AngularVelocity, double FrontGyro, double RollAcceleration, double YawAcceleration,
        double BootGap, double BootNormal, double BootDissipation, RollDynamics237.RotationalTerms? Coupling)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Balance239.Response? Balance239 { get; init; }
    }
    internal sealed record ForceDetails238(double FrontCapacity, double RearCapacity, Vec215 BootForce, Vec215 BootArm,
        double BootDissipation, double SoilNewtons);
    internal readonly record struct Force(double FxFront, double FyFront, double FxRear, double FyRear, double FrontN,
        double RearN, double RearSlip, double FrontSlipAngle, double RearSlipAngle, double EngineRpm, double ClutchTorque,
        double TyreWatts, double SoilWatts, double DragWatts, double EngineLossWatts, double ClutchWatts,
        double BearingWatts, double EnginePower, Vec215 RiderForce, double RiderPower, double Tangent, double Curvature,
        double SteerRate, double RollMoment, double FrontRollLever, double FrontContactSpeed)
    {
        internal double Loss => TyreWatts + SoilWatts + DragWatts + EngineLossWatts + ClutchWatts + BearingWatts;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Audit237? Rotation { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ForceDetails238? Details238 { get; init; }
    }
    internal readonly record struct Step(State Before, State After, Force Forces, double Seconds);
    internal Strip244? Strip { get; set; }
    internal Timing241? Timing { get; set; }
    private readonly Geometry215 geometry;
    private readonly Vec215 seated;
    private readonly double release;
    private readonly Parameters p;
    private readonly Variant237? variant;
    private readonly RiderSupport216? support239;
    private readonly double mass, weight, a, b, length, radius, crankInertia, wheelInertia, riderFraction;
    private static Engine500Parameters EngineMap => Engine500Parameters.Default;
    private static RearWheelParameters Rear => RearWheelParameters.Default;
    private const double VerticalStiffness = 150_000;
    private const double Gravity = LoadBasedTyreGrip.GravityMetersPerSecondSquared;

    internal ReducedPlant236(Geometry215 baseline, Vec215 seated, double release, Parameters p, Variant237? variant = null)
    {
        geometry = new(baseline.Base, Axes215.All, variant?.Boot == true ? new Leg216() : null, gameOptions: baseline.GameOptions);
        this.seated = seated;
        this.release = release;
        this.p = p;
        this.variant = variant;
        if (variant is { Pads239: true }) support239 = new RiderSupport216(QuadraticPads: true);
        if (variant is { Load: LoadResponse238.SeparateAxles } &&
            !(variant.FrontLoadSeconds > 0 && variant.RearLoadSeconds > 0))
            throw new ArgumentOutOfRangeException(nameof(variant));
        mass = geometry.Base.Mass;
        weight = mass * Gravity;
        a = geometry.Base.FrameFront.X;
        b = -geometry.Base.FrameRear.X;
        length = a + b;
        radius = geometry.Base.Radius;
        crankInertia = geometry.Base.CrankInertia;
        wheelInertia = geometry.Base.WheelInertia;
        riderFraction = geometry.Base.RiderFraction;
        if (!(p.Friction > 0 && p.GearRatio > 0 && p.LoadTimeSeconds > 0 && p.PitchTimeSeconds > 0 &&
            p.RiderSpring > 0 && p.ClutchMaxNm > 0 && p.SteeringRate > 0 && p.LoadExponent >= 0 && p.LoadExponent < .5 &&
            p.SoilShare >= 0 && p.SoilShare < 1 && p.UnbracedForeAft is >= 0 and <= 1 && p.UnbracedLateral is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(p));
    }

    internal State Map(Geometry215 g, State215 s, Forces215? forces)
    {
        var m = g.Motion(s);
        double totalSteeringRollRate = m.BodyRate.X + (m.BodyRate.Y * Math.Sin(s.Pose.Roll) +
            m.BodyRate.Z * Math.Cos(s.Pose.Roll)) * Math.Tan(s.Pose.Pitch);
        var heading = new Vec215(Math.Cos(s.Pose.Yaw), Math.Sin(s.Pose.Yaw), 0);
        double ax = forces is null ? 0 : (forces.GroundForce + forces.Drag).Dot(heading) / mass;
        var reduced = new State(s.Time, s.Center.Plane, s.Momentum.Plane / mass, s.Pose.Yaw, m.WorldRate.Z,
            s.Pose.Roll, totalSteeringRollRate, s.Steer, s.Wheel / wheelInertia - m.BodyRate.Y,
            s.Crank / crankInertia - m.BodyRate.Y, s.Rider, m.RiderRate,
            Math.Clamp(forces?.Front.Normal ?? StaticFront(s.Rider), 0, weight), s.Pose.Pitch, ax, 0, s.Command, s.Next);
        if (variant is null) return reduced;
        var rates = RollDynamics237.FromWorld(reduced.Yaw, reduced.Pitch, m.WorldRate);
        return reduced with { RollRate = rates.Roll, YawRate = rates.Yaw,
            Extra = new(rates.Pitch, s.Center.Z, s.Momentum.Z / mass, s.Center.Z - SupportHeight(reduced),
                variant.Boot ? s.Leg.Extension : 0, variant.Boot ? m.LegRate : 0)
            { RearSupport = variant.Load == LoadResponse238.SeparateAxles ? weight - reduced.FrontLoad : null } };
    }

    internal State215 Footprint(State state)
    {
        var pose = Attitude215.Pose(state.Yaw, state.Pitch, state.Roll);
        double height = state.Extra?.Height ?? SupportHeight(state);
        return new State215(state.Time, new(state.XY.X, state.XY.Y, height), default, pose, default,
            state.Rider, default, state.Engine * crankInertia, state.Wheel * wheelInertia, state.Steer, state.Active, state.Next)
        { Leg = state.Extra is { } e && variant?.Boot == true ? new(e.FootExtension, 0) : default };
    }

    internal (int Part, double Bottom) LowestHardPart(SpatialBike36 shape, State s) =>
        shape.Parts(geometry, Footprint(s)).Where(p => p.GroundHard)
            .Select((p, index) => (Part: index, p.Bottom)).MinBy(x => x.Bottom);

    internal Vec215 Angular239(State state)
    {
        var shell = Footprint(state);
        var bodyRate = shell.Pose.Body(AngularVelocity(state));
        shell = shell with { Wheel = (state.Wheel + bodyRate.Y) * wheelInertia,
            Crank = (state.Engine + bodyRate.Y) * crankInertia };
        return geometry.WithRates(shell, bodyRate, state.RiderRate, state.Extra?.FootRate ?? 0).Angular;
    }

    internal bool UsesGroundSweep239 => variant?.GroundSweep239 == true;

    internal double SweptGround239(Step step, double startGround, double endGround)
    {
        // Dense reduced geometry linearly interpolates Euler, rider and COM
        // coordinates. Yaw and leg travel leave rigid chassis bottom heights invariant.
        var (a, b) = (step.Before, step.After);
        double theta = Math.Abs(b.Pitch - a.Pitch) + Math.Abs(b.Roll - a.Roll);
        double steer = Math.Abs(b.Steer - a.Steer);
        double rider = riderFraction * (b.Rider - a.Rider).Norm;
        const double maxChassisArm = 1.12, barSteeringArm = .75;
        double arm = maxChassisArm + riderFraction * Math.Max(a.Rider.Norm, b.Rider.Norm);
        double secondDerivative = theta * theta * arm + 2 * theta * (rider + steer * barSteeringArm) +
            steer * steer * barSteeringArm;
        // A twice-differentiable vertex differs from its endpoint chord by <= M/8.
        return Math.Min(startGround, endGround) - secondDerivative / 8;
    }

    internal double Ground239(SpatialBike36 shape, State s) => shape.GroundMargin(geometry, Footprint(s));

    private static readonly SpatialBike36 DefaultShape239 = new();

    internal State MatchSupport239(State state, double height)
    {
        var ext = state.Extra!.Value;
        return state with { Extra = ext with { Height = height, HeightBias = height - SupportHeight(state) } };
    }
    private double SupportHeight(State state) => (radius - geometry.Base.FrameRear.Y) * Math.Cos(state.Roll) -
        weight / (2 * VerticalStiffness) + Attitude215.Pose(state.Yaw, state.Pitch, state.Roll).Apply(state.Rider).Z * riderFraction;

    internal readonly record struct ContactMapping237(Patch215 Front, Patch215 Rear, Vec215 W);

    internal ContactMapping237 ContactSnapshot(State s)
    {
        var shell = Footprint(s) with { Momentum = new(s.Velocity.X * mass, s.Velocity.Y * mass, (s.Extra?.VerticalSpeed ?? 0) * mass) };
        var w = AngularVelocity(s);
        var m = new Kinematics215(shell.Pose.Body(w), w, s.RiderRate, default, s.Extra?.FootRate ?? 0);
        return new(geometry.Contact(shell, m, true, 0), geometry.Contact(shell, m, false, 0), w);
    }

    private static Vec215 AngularVelocity(State s) => s.Extra is { } e
        ? RollDynamics237.ToWorld(s.Yaw, s.Pitch, new(s.RollRate, e.PitchRate, s.YawRate))
        : new Vec215(Math.Cos(s.Yaw), Math.Sin(s.Yaw), 0) * s.RollRate + Vec215.Up * s.YawRate;

    internal (double Inner, double Outer) Margins244(RacingLineGeometry audit, SpatialBike36 shape, State s)
    {
        var parts = shape.Parts(geometry, Footprint(s));
        Span<MechanicalCapsule> projected = stackalloc MechanicalCapsule[parts.Length];
        for (int i=0; i<parts.Length; i++) projected[i]=parts[i].Project();
        return Strip?.Clearance(projected) ?? audit.ShapedMargins(projected);
    }

    internal (double Boundary, double Outer, double Ground) Clearance(RacingLineGeometry audit, SpatialBike36 shape, State s)
    {
        var pose = Footprint(s);
        var parts = shape.Parts(geometry, pose);
        Span<MechanicalCapsule> capsules = stackalloc MechanicalCapsule[parts.Length];
        double ground = double.PositiveInfinity;
        for (int i = 0; i < parts.Length; i++)
        {
            capsules[i] = parts[i].Project();
            if (parts[i].GroundHard) ground = Math.Min(ground, parts[i].Bottom);
        }
        if (Strip is { } strip)
        {
            var (inner, outer) = strip.Clearance(capsules);
            return (Math.Min(inner, outer), outer, ground);
        }
        if (variant?.SharedGeometry == true)
        {
            var margins = audit.ProjectedClearancePair(capsules);
            return (margins.Boundary, margins.Outer, ground);
        }
        return (audit.ProjectedClearance(capsules, reuseExact: true), audit.ProjectedOuterClearance(capsules), ground);
    }

    internal static (double Boundary, double Ground) Travel(Step step, State215 before, State215 after)
    {
        // Dense geometry uses the interpolated reduced coordinates. Bound all
        // projected endpoints by centre travel plus angular and joint travel.
        var (a, b) = (step.Before, step.After);
        double roll = Math.Abs(b.Roll - a.Roll);
        double angle = roll + Math.Abs(b.Yaw - a.Yaw) + Math.Abs(b.Pitch - a.Pitch);
        double joints = .76 * Math.Abs(b.Steer - a.Steer) + .55 * (b.Rider - a.Rider).Norm +
            1.15 * Math.Abs((b.Extra?.FootExtension ?? 0) - (a.Extra?.FootExtension ?? 0));
        double arm = Math.Max(1.12 + .49 * Math.Max(a.Rider.Norm, b.Rider.Norm), 1.30);
        double verticalCenter = Math.Abs(before.Center.Z - after.Center.Z);
        double verticalReserve = roll * .50 + angle * .58 * Math.Max(a.Rider.Norm, b.Rider.Norm) + .55 * Math.Abs(b.Rider.Z - a.Rider.Z);
        return ((b.XY - a.XY).Norm + angle * arm + joints,
            verticalCenter + verticalReserve + (roll + Math.Abs(b.Pitch - a.Pitch)) * arm + joints);
    }

    internal Step Advance(State start, Activation215[] tape, double duration)
    {
        double end = start.Time + duration;
        while (start.Next < tape.Length && tape[start.Next].Time <= start.Time + 5e-12)
        {
            var next = tape[start.Next];
            if (next.Time < start.Time - 5e-10 || next.Requested > next.Time) throw new InvalidOperationException("R command chronology");
            next.Command.Validate();
            start = start with { Active = next.Command, Next = start.Next + 1 };
        }
        if (start.Next < tape.Length) end = Math.Min(end, tape[start.Next].Time);
        if (release > start.Time + 5e-12) end = Math.Min(end, release);
        double dt = end - start.Time;
        if (!(dt > 0) || dt > .020000001) throw new InvalidOperationException("R clock interval");
        var predictor = Evaluate(start, start, dt * .5);
        var middle = Integrate(start, start, predictor, dt * .5);
        var force = Evaluate(start, middle, dt);
        var after = Integrate(start, middle, force, dt) with { Time = end };
        return new(start, after, force.Output, dt);
    }

    private readonly record struct Derivative(Vec214 Accel, Vec215 RiderAccel, double RollAccel, double YawAccel,
        double Steer, double Front, double Pitch, double Engine, double Wheel, double Ax, double FrontAir, Force Output,
        double VerticalAccel = 0, double FootAccel = 0, double? PitchRate = null, double? RearSupport = null, double? Stroke = null);

    private bool DynamicPitch => variant?.Load is LoadResponse238.DynamicPitch or LoadResponse238.DynamicPitchAndHeave;
    private bool DynamicHeight => variant?.Heave == true || variant?.Load == LoadResponse238.DynamicPitchAndHeave;

    // Instantaneous force substitution only. No state integration uses a reference load.
    internal Force Probe238(State state, (double Front, double Rear)? referenceLoads = null) =>
        Evaluate(state, state, .00010, referenceLoads).Output;

    private State Integrate(State s, State sample, Derivative f, double dt)
    {
        var next = s with
        {
        Time = s.Time + dt, XY = s.XY + sample.Velocity * dt, Velocity = s.Velocity + f.Accel * dt,
        Yaw = s.Yaw + sample.YawRate * dt, YawRate = s.YawRate + f.YawAccel * dt,
        Roll = s.Roll + sample.RollRate * dt, RollRate = s.RollRate + f.RollAccel * dt,
        Steer = f.Steer, Rider = s.Rider + sample.RiderRate * dt, RiderRate = s.RiderRate + f.RiderAccel * dt,
        Wheel = f.Wheel, Engine = f.Engine, FrontLoad = f.Front, Pitch = f.Pitch,
        Ax = f.Ax, FrontAirSeconds = f.FrontAir
        };
        if (s.Extra is not { } ext) return next;
        double vertical = ext.VerticalSpeed + dt * f.VerticalAccel;
        double z = DynamicHeight ? ext.Height + (ext.VerticalSpeed + vertical) * .5 * dt : SupportHeight(next) + ext.HeightBias;
        double footRate = f.Stroke ?? (ext.FootRate + dt * f.FootAccel);
        return next with { Extra = new(f.PitchRate ?? (next.Pitch - s.Pitch) / dt, z,
            DynamicHeight ? vertical : (z - ext.Height) / dt, ext.HeightBias,
            ext.FootExtension + (f.Stroke ?? ((ext.FootRate + footRate) * .5)) * dt, footRate) { RearSupport = f.RearSupport } };
    }

    private Derivative Evaluate(State start, State s, double dt, (double Front, double Rear)? referenceLoads = null)
    {
        var (sin, cos) = Math.SinCos(s.Yaw);
        var forward = new Vec214(cos, sin);
        var left = new Vec214(-sin, cos);
        double speed = s.Velocity.Norm, u = s.Velocity.Dot(forward);
        double delta = Math.Clamp(start.Active.Bike.SteeringRadians - start.Steer,
            -p.SteeringRate * dt, p.SteeringRate * dt);
        double steer = start.Steer + delta;
        var shell = Footprint(s) with { Momentum = new(s.Velocity.X * mass, s.Velocity.Y * mass, (s.Extra?.VerticalSpeed ?? 0) * mass),
            Steer = start.Steer + delta * .5 };
        var heading = new Vec215(cos, sin, 0);
        var wWorld = s.Extra is null ? heading * s.RollRate + Vec215.Up * s.YawRate : AngularVelocity(s);
        var kinematics = new Kinematics215(shell.Pose.Body(wWorld), wWorld, s.RiderRate, default, s.Extra?.FootRate ?? 0);
        var frontPatch = geometry.Contact(shell, kinematics, true, delta / dt);
        var rearPatch = geometry.Contact(shell, kinematics, false, 0);
        double frontLateralSpeed = frontPatch.Velocity.Dot(frontPatch.Side);
        double frontSpeed = frontPatch.Velocity.Dot(frontPatch.Forward);
        double rearSide = rearPatch.Velocity.Dot(rearPatch.Side);
        double rearSpeed = rearPatch.Velocity.Dot(rearPatch.Forward);
        double drag = LongitudinalDynamics.ProvisionalBaseResistanceForceNewtons +
            LongitudinalDynamics.ProvisionalQuadraticResistanceCoefficient * speed * speed;
        double height = Math.Clamp(.542 + riderFraction * (s.Rider.Z - seated.Z), .39, .69);
        double fTarget = Math.Clamp(StaticFront(s.Rider) - height * (mass * s.Ax + drag * u / Math.Sqrt(speed * speed + .25)) / length, 0, weight);
        double fz = Math.Clamp(s.FrontLoad, 0, weight), rz = weight - fz;
        bool separateAxles = s.Extra?.RearSupport is not null;
        if (s.Extra?.RearSupport is { } rearSupport)
        {
            fz = frontPatch.Gap < 0 ? fz : 0;
            rz = rearPatch.Gap < 0 ? Math.Clamp(rearSupport, 0, weight) : 0;
            double sum = fz + rz;
            if (sum > 0)
            {
                fz *= weight / sum;
                rz = weight - fz;
            }
        }
        if (DynamicPitch || DynamicHeight)
        {
            fz = Normal237(frontPatch);
            rz = Normal237(rearPatch);
        }
        double bootGap = 0, bootNormal = 0, bootLoss = 0, footActuator = 0, footSpeed = 0, footJac = 0;
        var bootForce = default(Vec215);
        var bootArm = default(Vec215);
        double? stroke = null;
        if (geometry.Leg is { } leg && s.Extra is { } boot)
        {
            var link = leg.At(geometry, boot.FootExtension);
            var point = leg.Foot(geometry, shell, Effective241 ? kinematics with { LegRate = 0 } : kinematics, link);
            if (Effective241)
            {
                // Initial virtual-work estimate at zero stroke speed. Use the actual moving
                // shoe for the external wrench, including the velocity of the new stroke.
                double normal = Math.Clamp(-leg.GroundStiffness * point.Gap, 0, Actuator215.Limited.MaxForce);
                footJac = link.ShoeColumn.Norm;
                double reaction = normal * shell.Pose.Apply(link.ShoeColumn).Z / footJac;
                stroke = Stroke241(start.Extra!.Value.FootExtension, start.Active.LeftFoot, reaction, footJac, dt);
                footActuator = 460 * (start.Active.LeftFoot - boot.FootExtension);
                footSpeed = stroke.Value * footJac;
                var trunk = (seated + start.Active.Target - s.Rider) * p.RiderSpring - s.RiderRate * p.RiderDamper;
                if (variant!.Game!.FixedHeight) trunk = trunk with { Z = -s.RiderRate.Z * p.RiderDamper };
                double available = Math.Max(0, Actuator215.Limited.MaxPower - Math.Abs(trunk.Dot(s.RiderRate)));
                double budget = Math.Min(1, Math.Min(Actuator215.Limited.MaxForce / Math.Max(1e-12, trunk.Norm + Math.Abs(footActuator)),
                    available / Math.Max(1e-12, Math.Abs(footActuator * footSpeed))));
                stroke *= budget;
                footSpeed *= budget;
                // FootContact215.At adds precisely this last column. Reuse its arm and gap.
                point = point with { Velocity = point.Velocity + point.LegColumns[0] * stroke.Value };
            }
            var contact = CompliantContact216.Evaluate(point.Gap, point.Normal, point.Velocity,
                leg.GroundStiffness, leg.GroundDamping, leg.GroundFriction);
            double cap = Math.Min(1, Actuator215.Limited.MaxForce / Math.Max(1e-12, contact.Force.Z));
            if (variant?.Game?.Shoe == Shoe241.Disabled) cap = 0;
            bootForce = contact.Force * cap;
            bootGap = point.Gap;
            bootNormal = bootForce.Z;
            bootLoss = contact.Dissipation * cap;
            if (variant?.FootFriction is { } friction && friction != BootFriction238.Full)
            {
                var horizontal = bootForce - Vec215.Up * bootNormal;
                var axis = friction == BootFriction238.AlongOnly ? heading : new Vec215(-sin, cos, 0);
                var retained = friction == BootFriction238.NormalOnly ? default : axis * horizontal.Dot(axis);
                bootLoss = Math.Max(0, bootLoss + (horizontal - retained).Dot(point.Velocity));
                bootForce = Vec215.Up * bootNormal + retained;
            }
            bootArm = point.Arm;
            if (!Effective241)
            {
                footJac = link.Derivative.Norm;
                footSpeed = boot.FootRate * footJac;
                footActuator = 460 * (start.Active.LeftFoot - boot.FootExtension) - 88 * footSpeed;
            }
        }
        if (DynamicPitch && !DynamicHeight && fz + rz > 0)
        {
            // Make the geometric compression ratio carry the vertical load of the
            // algebraic carrier, after accounting for the genuine external boot reaction.
            fz *= Math.Max(0, weight - bootNormal) / (fz + rz);
            rz = Math.Max(0, weight - bootNormal - fz);
        }
        if (variant is { Boot: true, Heave: false } && !DynamicPitch && bootNormal > 0)
        {
            double remaining = Math.Max(0, weight - bootNormal);
            double frontShare = (bootArm - rearPatch.Arm).Dot(heading) / length;
            if (separateAxles && (frontPatch.Gap >= 0 || rearPatch.Gap >= 0))
            {
                fz = frontPatch.Gap < 0 ? remaining : 0;
                rz = rearPatch.Gap < 0 ? remaining : 0;
            }
            else
            {
                fz = Math.Clamp(fz - bootNormal * frontShare, 0, remaining);
                rz = remaining - fz;
            }
        }
        if (referenceLoads is { } measured)
            (fz, rz) = measured;
        double frontScale = HandlingContact.Scale(frontSpeed, .115, p.Friction * Gravity);
        double rearScale = HandlingContact.Scale(rearSpeed, .104, p.Friction * Gravity);
        double fCap = Capacity(fz, weight * b / length), rCap = Capacity(rz, weight * a / length);
        double fyF = -fCap * frontLateralSpeed / Math.Sqrt(frontLateralSpeed * frontLateralSpeed + frontScale * frontScale);
        double soilCap = Math.Min(rCap, GamePhysics232.SoilShare(rz, rearSide, rearScale, p.SoilShare));
        double shear = rCap - soilCap, soil = -soilCap * rearSpeed / Math.Sqrt(rearSpeed * rearSpeed + .25);
        var mapping = Drive(s, start, dt, p.GearRatio, rearSpeed, rearSide / rearScale, shear);
        double fxR = mapping.Fx, fyR = mapping.Fy;
        var dragForce = s.Velocity * (-drag / Math.Sqrt(speed * speed + .25));
        var frontForce = frontPatch.Side * fyF + Vec215.Up * fz;
        var rearForce = rearPatch.Forward * (fxR + soil) + rearPatch.Side * fyR + Vec215.Up * rz;
        var force = variant?.Boot == true ? (frontForce + rearForce + bootForce).Plane + dragForce : (frontForce + rearForce).Plane + dragForce;
        var accel = force / mass;
        double ax = accel.Dot(forward);
        double ay = accel.Dot(left);
        LegGeometry216? limb = support239 is not null ? geometry.Leg?.At(geometry, s.Extra?.FootExtension ?? 0) : null;
        var torso = s.Rider + (variant?.Pads239 == true ? limb?.TorsoShift ?? default : default);
        var torsoRate = s.RiderRate + (variant?.Pads239 == true ? (limb?.TorsoColumn ?? default) * (s.Extra?.FootRate ?? 0) : default);
        var pads = support239 is not null && geometry.Leg is { } supportLeg
            ? supportLeg.Pads(support239, geometry, shell, kinematics, delta / dt) : null;
        var rider = (seated + start.Active.Target - torso) * p.RiderSpring - torsoRate * p.RiderDamper;
        if (variant?.Game?.FixedHeight == true)
            rider = rider with { Z = -torsoRate.Z * p.RiderDamper };
        double riderPower = rider.Dot(torsoRate);
        double scale = Math.Min(1, Math.Min(Actuator215.Limited.MaxForce / Math.Max(1e-12, rider.Norm + Math.Abs(footActuator)),
            Actuator215.Limited.MaxPower / Math.Max(1e-12, Math.Abs(riderPower) + Math.Abs(footActuator * footSpeed))));
        rider *= scale;
        // The seating and peg reactions carry the braced part of the carrier
        // acceleration. Only the residual drives the relative rider coordinate.
        var riderAccel = rider / geometry.Base.ReducedMass -
            new Vec215(ax * p.UnbracedForeAft, ay * p.UnbracedLateral, 0) / (1 - riderFraction);
        var footMoment = bootArm.Cross(bootForce);
        var moment = frontPatch.Arm.Cross(frontForce) + rearPatch.Arm.Cross(rearForce);
        if (variant?.Boot == true) moment += footMoment;
        double yawMoment = moment.Z;
        double gyroscopicRoll = wheelInertia * s.Wheel * s.YawRate;
        double riderMoment = geometry.Base.ReducedMass * (s.Rider.Z * riderAccel.Y - s.Rider.Y * riderAccel.Z);
        double rollTorque = moment.Dot(heading) +
            gyroscopicRoll + riderMoment - p.RollDamping * s.RollRate;
        double pitchTarget = (weight - 2 * fTarget) / (VerticalStiffness * length) - (weight - 2 * StaticFront(s.Rider)) /
            (VerticalStiffness * length);
        double nextPitch = Relax(start.Pitch, pitchTarget, dt, p.PitchTimeSeconds);
        double? pitchRate = null;
        double pitchAcceleration = 0, pitchCompliance = 0;
        if (DynamicPitch && start.Extra is { } pitchStart && s.Extra is { } pitchSample)
        {
            var pitchAxis = heading.Cross(Vec215.Up);
            double frontLever = frontPatch.Arm.Cross(Vec215.Up).Dot(pitchAxis);
            double rearLever = rearPatch.Arm.Cross(Vec215.Up).Dot(pitchAxis);
            double contactLeverSquared = (fz > 0 ? frontLever * frontLever : 0) + (rz > 0 ? rearLever * rearLever : 0);
            // Midpoint compliance linearization. This adds no target torque or artificial support.
            pitchCompliance = contactLeverSquared * (750 * dt + .25 * VerticalStiffness * dt * dt);
            double implicitInertia = geometry.Central.Y + geometry.Base.ReducedMass *
                (s.Rider.X * s.Rider.X + s.Rider.Z * s.Rider.Z) +
                contactLeverSquared * (750 * dt + .25 * VerticalStiffness * dt * dt);
            pitchAcceleration = moment.Dot(pitchAxis) / implicitInertia;
            pitchRate = pitchStart.PitchRate + dt * pitchAcceleration;
            nextPitch = start.Pitch + dt * pitchSample.PitchRate;
        }
        double rollAccel = rollTorque / (Geometry215.RollInertia + geometry.Base.ReducedMass * s.Rider.Z * s.Rider.Z);
        double yawAccel = yawMoment / geometry.Base.YawCentral;
        RollDynamics237.RotationalTerms? terms = null;
        Balance239.Response? balance239 = null;
        if (variant is { CoupledPitch239: true } && start.Extra is { } origin && s.Extra is { } coupled)
        {
            var riderInput = variant.FreeRider239
                ? rider + (pads?.Force ?? default) - shell.Pose.Body(frontForce + rearForce) * riderFraction +
                    shell.Pose.Body(bootForce) * (1 - riderFraction)
                : riderAccel;
            balance239 = Balance239.Solve(geometry, shell, kinematics, new(s.RollRate, coupled.PitchRate, s.YawRate),
                s.Wheel, s.Engine, (mapping.EndRim - start.Wheel) / dt, (mapping.EndEngine - start.Engine) / dt,
                riderInput, moment, pitchCompliance, p.RollDamping, variant.FreeRider239);
            var coupledResponse = balance239.Value;
            (rollAccel, pitchAcceleration, yawAccel) = coupledResponse.Acceleration;
            riderAccel = coupledResponse.RiderAcceleration;
            pitchRate = origin.PitchRate + dt * pitchAcceleration;
            nextPitch = start.Pitch + dt * coupled.PitchRate;
        }
        else if (variant?.Coupled == true && s.Extra is { } reduced)
        {
            double pitchAccel = DynamicPitch ? pitchAcceleration :
                ((pitchTarget - s.Pitch) / p.PitchTimeSeconds - reduced.PitchRate) / p.PitchTimeSeconds;
            terms = RollDynamics237.Coupled(geometry, shell, kinematics, s.YawRate, s.RollRate, reduced.PitchRate,
                pitchAccel, s.Wheel, s.Engine, (mapping.EndRim - start.Wheel) / dt,
                (mapping.EndEngine - start.Engine) / dt, riderAccel, moment, p.RollDamping,
                variant.RearGyro, variant.CrankGyro, variant.CrossInertia);
            rollAccel = terms.Value.RollAcceleration;
            yawAccel = terms.Value.YawAcceleration;
        }
        double bearing = Rear.BearingResistanceNewtonMeterSeconds * mapping.Rim * mapping.Rim;
        double tyre = Math.Max(0, -fyF * frontLateralSpeed + fxR * (radius * mapping.Rim - rearSpeed) - fyR * rearSide);
        var o = new Force(0, fyF, fxR + soil, fyR, fz, rz, (radius * mapping.Rim - rearSpeed) /
            Math.Sqrt(rearSpeed * rearSpeed + Rear.LowSpeedMetersPerSecond * Rear.LowSpeedMetersPerSecond),
            Math.Atan2(frontLateralSpeed, Math.Max(.15, Math.Abs(frontSpeed))), Math.Atan2(rearSide, Math.Max(.15, Math.Abs(rearSpeed))),
            s.Engine * 30 / Math.PI, mapping.Clutch, tyre, -soil * rearSpeed, -dragForce.Dot(s.Velocity), mapping.Pump,
            mapping.ClutchLoss, bearing, mapping.Power, rider, rider.Dot(torsoRate),
            speed > 1e-8 ? s.Velocity.Dot(accel) / speed : 0,
            speed > 1e-8 ? (s.Velocity.X * accel.Y - s.Velocity.Y * accel.X) / (speed * speed * speed) : 0, delta / dt,
            rollTorque, frontPatch.Arm.Cross(frontPatch.Side).Dot(heading), frontSpeed);
        if (variant is not null)
            o = o with { TyreWatts = o.TyreWatts + bootLoss, RiderPower = o.RiderPower + footActuator * footSpeed * scale,
                Rotation = new(frontPatch.Arm, rearPatch.Arm, frontPatch.Velocity, rearPatch.Velocity,
                    frontPatch.Gap, rearPatch.Gap, frontPatch.Arm.Cross(frontPatch.Side * fyF),
                    rearPatch.Arm.Cross(rearPatch.Side * fyR), frontPatch.Arm.Cross(Vec215.Up * fz) + rearPatch.Arm.Cross(Vec215.Up * rz),
                    footMoment, wWorld, 0, rollAccel, yawAccel, bootGap, bootNormal, bootLoss, terms) { Balance239 = balance239 } };
        if (variant is { Diagnostics238: true })
            o = o with { Details238 = new(fCap, rCap, bootForce, bootArm, bootLoss, -soil) };
        double vertical = 0, legAcceleration = 0;
        if (DynamicHeight)
        {
            int contacts = (frontPatch.Gap < 0 ? 1 : 0) + (rearPatch.Gap < 0 ? 1 : 0);
            double denominator = 1 + contacts * (750 * dt + .25 * VerticalStiffness * dt * dt) / mass;
            vertical = (fz + rz + bootNormal - weight) / (mass * denominator);
        }
        if (!Effective241 && geometry.Leg is { } modelLeg && s.Extra is { } foot)
        {
            var link = modelLeg.At(geometry, foot.FootExtension);
            double joint = shell.Pose.Apply(link.ShoeColumn).Dot(bootForce);
            double excess = foot.FootExtension - Math.Clamp(foot.FootExtension, 0, 1);
            double stop = 6000 * excess + (excess == 0 ? 0 : 60 * foot.FootRate);
            double implicitStiffness = bootGap < 0 ? modelLeg.GroundStiffness * link.ShoeColumn.Z * link.ShoeColumn.Z : 0;
            double inertia = Math.Max(.05, link.Inertia) + .25 * dt * dt * implicitStiffness + 44 * dt * footJac * footJac;
            legAcceleration = (footActuator * footJac * scale + joint - stop) / inertia;
            if (variant?.Pads239 == true)
                legAcceleration += ((pads?.LegForce ?? 0) + rider.Dot(link.TorsoColumn)) / inertia;
        }
        double front = DynamicPitch || DynamicHeight ? fz : Relax(start.FrontLoad, fTarget, dt,
            variant is { Load: LoadResponse238.SeparateAxles } axles ? axles.FrontLoadSeconds : p.LoadTimeSeconds);
        double? rear = start.Extra?.RearSupport is { } priorRear
            ? Relax(priorRear, weight - fTarget, dt, variant!.RearLoadSeconds) : null;
        bool frontAir = DynamicPitch || separateAxles ? fz == 0 : fTarget <= 0 && fz < .035 * weight;
        return new(accel, riderAccel, rollAccel, yawAccel, steer, front,
            nextPitch, mapping.EndEngine, mapping.EndRim,
            Relax(start.Ax, ax, dt, .023), frontAir ? start.FrontAirSeconds + dt : 0, o,
            vertical, legAcceleration, pitchRate, rear, stroke);
    }

    private static double Normal237(Patch215 contact) => contact.Gap >= 0 ? 0 :
        -VerticalStiffness * contact.Gap + 1500 * Math.Min(1, -contact.Gap / .002) * Math.Max(0, -contact.NormalSpeed);

    private readonly record struct DriveTrial(double Fx, double Fy, double Rim, double EndEngine, double EndRim,
        double Clutch, double ClutchLoss, double Pump, double Power);

    private DriveTrial Drive(State s, State start, double dt, double gear, double u, double side, double capacity)
    {
        double speed = Math.Max(0, s.Engine), rpm = speed * 30 / Math.PI, throttle = start.Active.Bike.Drive;
        double lossTorque = .0085 * (1 - throttle) * speed + .0007 * speed;
        double engineTorque = throttle * (Engine500.Torque(rpm) + .0007 * speed);
        double engineFree = start.Engine + dt * (engineTorque - lossTorque) / crankInertia;
        double engagement = start.Time >= release - 5e-12 ? Quad((rpm - 1500) / 2500) : 0;
        double clutchMax = p.ClutchMaxNm * engagement;
        double relaxation = capacity * (radius * radius / wheelInertia + 1 / mass) * Rear.MinimumContactRelaxationSeconds;
        double slipScale = Math.Sqrt(Rear.LongitudinalSlipStiffnessRatio * Rear.LongitudinalSlipStiffnessRatio *
            (u * u + Rear.LowSpeedMetersPerSecond * Rear.LowSpeedMetersPerSecond) + relaxation * relaxation);
        double old = start.Wheel;
        double end = old;
        double clutch = 0;
        double residualBound = dt * (clutchMax * gear / EngineMap.Efficiency + radius * capacity +
            .05 + Math.Abs(old) * Rear.BearingResistanceNewtonMeterSeconds) / wheelInertia + .01;
        double low = old - residualBound, high = old + residualBound;
        for (int i = 0; i < 13; i++)
        {
            end = (low + high) * .5;
            var (fx, _) = Tyre((old + end) * .5);
            // Equal and opposite gear-side torques. The analytic lock impulse
            // sets the relative speed, limited by centrifugal clutch capacity.
            double available = (engineFree - gear * end) * crankInertia / dt;
            clutch = Math.Clamp(available, -clutchMax, clutchMax);
            double delivered = clutch * gear * (clutch < 0 ? 1 / EngineMap.Efficiency : EngineMap.Efficiency);
            double wanted = old + dt * (delivered - radius * fx -
                Rear.BearingResistanceNewtonMeterSeconds * (old + end) * .5) / wheelInertia;
            if (wanted > end) low = end; else high = end;
        }
        end = (low + high) * .5;
        double rim = (old + end) * .5;
        var (force, lateral) = Tyre(rim);
        clutch = Math.Clamp((engineFree - gear * end) * crankInertia / dt, -clutchMax, clutchMax);
        double crank = Math.Max(0, engineFree - dt * clutch / crankInertia);
        double clutchLoss = Math.Max(0, clutch * ((start.Engine + crank) * .5 - gear * rim));
        clutchLoss += Math.Abs(clutch * gear * rim) * (clutch < 0 ? 1 / EngineMap.Efficiency - 1 : 1 - EngineMap.Efficiency);
        return new(force, lateral, rim, crank, end, clutch, clutchLoss, lossTorque * speed, engineTorque * speed);

        (double, double) Tyre(double current) => GamePhysics232.Tyre(capacity, radius * current - u, side, Math.Max(1e-6, slipScale));
        static double Quad(double x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    }

    private double StaticFront(Vec215 rider) => weight * (b + riderFraction * rider.X) / length;
    internal double Kinetic(State s) => .5 * (mass * s.Velocity.Dot(s.Velocity) + wheelInertia * s.Wheel * s.Wheel +
        crankInertia * s.Engine * s.Engine + geometry.Base.YawCentral * s.YawRate * s.YawRate +
        Geometry215.RollInertia * s.RollRate * s.RollRate + geometry.Base.ReducedMass * s.RiderRate.Dot(s.RiderRate));
    private double Capacity(double normal, double nominal) => normal <= 0 ? 0 :
        p.Friction * normal * Math.Pow(Math.Max(.12, normal / nominal), -p.LoadExponent);
    private static double Relax(double from, double to, double dt, double tau) => to + (from - to) * Math.Exp(-dt / tau);
}
