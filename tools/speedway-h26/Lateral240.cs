using SharedWorldSpeedway;
using StateR = SpeedwayHandling.ReducedPlant236.State;
using ForceR = SpeedwayHandling.ReducedPlant236.Force;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private enum LateralMode240 { Fixed, Contact, Viability }
    private sealed record Policy240(Tune239 Tune, LateralMode240 Mode, double InwardLimit,
        bool Atlas, double PreviewCost, double MoveWide, double BrakeRate, double Slide, int Proposals = 7, double LaunchCeiling = 0);
    private sealed record AtlasCell240(double Speed, double Ay, double Roll, double RiderY, double Beta,
        double FrontFraction, double Ground);
    private sealed record Decision240(double Time, double Station, double RawAy, double DesiredAy, double ActualAy,
        double LeanGoal, double Roll, double RollRate, Vec215 Angular, double Yaw, double VelocityHeading,
        double RiderY, double FootNormal, double FrontN, double RearN, double FrontUtilization, double RearUtilization,
        double Ground, double Outer, double Outward, double DemandLimit, double PredictedAy, double PredictedOutward,
        double TargetKph, double LineFraction, int QueueLength, Activation215[] Pending, Command215 Active, Command215 Request);

    private static double AtlasLean240(AtlasCell240[] atlas, double speed, double ay, StateR s, ForceR? f)
    {
        if (ay <= 0) return -Math.Atan2(ay, Gravity216);
        double totalLoad = f is { } force ? force.FrontN + force.RearN : 0;
        double front = totalLoad > 1 ? f!.Value.FrontN / totalLoad : .44;
        double beta = Difference38(Math.Atan2(s.Velocity.Y, s.Velocity.X), s.Yaw);
        var closest = atlas.OrderBy(c => Math.Abs(c.Ay - ay) + .21 * Math.Abs(c.Speed - speed)).Take(4);
        double weighted = 0, sum = 0;
        foreach (var c in closest)
        {
            double w = 1 / (.35 + Math.Abs(c.Ay - ay) + .21 * Math.Abs(c.Speed - speed));
            double residual = c.Roll + Math.Atan2(c.Ay, Gravity216) + 1.15 * (s.Rider.Y - c.RiderY) +
                .13 * (beta - c.Beta) - .08 * (front - c.FrontFraction);
            weighted += w * residual;
            sum += w;
        }
        // Positive roll moment from external boot contact supports a little more inward lean.
        var footMoment = f?.Rotation?.FootMoment ?? default;
        var forward = new Vec215(Math.Cos(s.Yaw), Math.Sin(s.Yaw), 0);
        double supportTrim = -footMoment.Dot(forward) / Math.Max(480, totalLoad * .51);
        return -Math.Atan2(ay, Gravity216) + Math.Clamp(weighted / Math.Max(1e-8, sum) + supportTrim, -.09, .09);
    }

    private static Command215 Drive240(ReducedPlant236 model, double mass, Policy240 p, AtlasCell240[] atlas,
        StateR s, double station, RoadPoint road, ForceR? prior, Activation215[] tape, List<Decision240>? log, Technique241? technique = null)
    {
        var t = p.Tune;
        var recovery = technique?.Recovery;
        if (p.Mode == LateralMode240.Fixed && !p.Atlas && p.PreviewCost == 0 && p.MoveWide == 0 && p.BrakeRate == 0 && p.Slide == 0)
        {
            double raw = 0, want = 0, referenceLean = 0;
            var cmd = Command239(model, t, s, station, road, prior, tape, p.InwardLimit,
                (a, b, c) => (raw, want, referenceLean) = (a, b, c));
            if (p.LaunchCeiling > 0) cmd = cmd with { Bike = cmd.Bike with { Drive = (float)Math.Min(cmd.Bike.Drive, LaunchLimit()) } };
            Log(raw, want, referenceLean, p.InwardLimit, 0, 0, 0, t.Line, cmd);
            return cmd;
        }

        double speed = s.Velocity.Norm;
        var pos = model.Strip?.Position(road) ?? Frame.PhysicalPosition(road);
        double vHeading = speed > .6 ? Math.Atan2(s.Velocity.Y, s.Velocity.X) : s.Yaw;
        double headingError = Difference38(road.Heading, vHeading);
        double look = Math.Max(8, t.LeadMeters + .30 * (speed - 16));
        double HeadingK(double reference, double span) => model.Strip != null ? 0 :
            Difference38(Frame.RoadAt(reference + span, road.OffsetMeters).Heading,
                Frame.RoadAt(reference - span, road.OffsetMeters).Heading) / (2 * span);
        double curv = HeadingK(road.ReferenceMeters + .25 * look, .48 * look);
        double roadCurv = Math.Max(0, HeadingK(road.ReferenceMeters, 5));
        double upcoming = 0;
        double cornerMeters = 105;
        for (int d = 0; d <= 102; d += 3)
        {
            double k = Math.Max(0, HeadingK(road.ReferenceMeters + d, 4));
            if (d <= 1.75 * look) upcoming = Math.Max(upcoming, k);
            if (k >= .014 && cornerMeters == 105) cornerMeters = d;
        }
        double curveBlend = Smooth37((upcoming - .0015) / .017);
        double straightFrac = Math.Clamp(t.Line + p.MoveWide, .33, .85);
        double targetFraction = straightFrac + (t.Line - straightFrac) * Smooth37((upcoming - .007) / .024);
        double lateral = pos.InnerMeters - pos.WidthMeters * targetFraction;
        double outward = s.Velocity.Dot(new Vec214(Math.Sin(road.Heading), -Math.Cos(road.Heading)));
        double steerCurve = curv + 1.80 * headingError / look + 2.2 * lateral / (look * look);
        double rawAy = speed * speed * steerCurve;
        var delayed = Forecast240(model, s, tape, ReactionSeconds216, out var delayedForce);
        if (!double.IsFinite(delayed.Roll))
        {
            if (recovery != null) recovery.Fallbacks++;
            return Command238(s.Active.Bike.SteeringRadians, 0, new(.10, 0, -.02), 0);
        }

        double forceLimit = p.InwardLimit;
        if (p.Mode != LateralMode240.Fixed && delayedForce.Details238 is { } capacities)
        {
            double remainingRear = Math.Sqrt(Math.Max(0, capacities.RearCapacity * capacities.RearCapacity -
                delayedForce.FxRear * delayedForce.FxRear));
            forceLimit = Math.Min(forceLimit, (capacities.FrontCapacity + remainingRear + capacities.BootForce.Plane.Norm) / mass);
            if (p.Mode == LateralMode240.Viability && rawAy > 0)
            {
                var negativeRoll = Math.Min(delayed.Roll, 0);
                double baseline = model.Ground239(H36Footprint, delayed);
                double more = model.Ground239(H36Footprint, delayed with { Roll = negativeRoll - .08 });
                double slope = Math.Max(.14, (baseline - more) / .08);
                double predicted = Math.Max(0, -(delayed.RollRate + .12) * .10);
                double room = Math.Clamp(-negativeRoll + (baseline - .024) / slope - predicted, .38, .94);
                double groundLimit = Gravity216 * Math.Tan(room) * .98;
                // Keep authority to arrest measured outward transport when the tyre reserve is available.
                forceLimit = Math.Min(forceLimit, Math.Max(5.3, groundLimit));
            }
        }
        var plan = recovery?.Plan;
        var dynamicPlan = recovery?.Dynamic;
        double pressure = 0, blend = 1, groundRisk = 0;
        bool urgent = false;
        bool guarded = true;
        if (plan != null)
        {
            if (prior is { Details238: { } observed } last && last.FrontN + last.RearN > .8 * mass * Gravity216)
            {
                double ratio = (observed.FrontCapacity + observed.RearCapacity) / (last.FrontN + last.RearN);
                recovery!.GripEstimate += (recovery.GripEstimate == 0 ? 1 : .12) * (ratio - recovery.GripEstimate);
            }
            guarded = !plan.Selective || recovery!.GripEstimate < plan.GuardBelow;
            // Predict transport in the direction of the actual side velocity.
            double side = Math.Abs(outward);
            double reserve = Math.Max(2, forceLimit - speed * speed * roadCurv);
            double straight = (1 - Smooth37(roadCurv / .012)) * (1 - Smooth37((speed - 10) / 6));
            pressure = Pressure242(outward,pos.InnerMeters,pos.OuterMeters,reserve);
            double urgency = Math.Max(guarded || speed < 15 ? pressure : 0,straight);
            // A deployed shoe couples the line correction to a second ground contact.
            if (dynamicPlan != null && t.Foot > 0) urgency *= dynamicPlan.FootScale;
            rawAy += plan.Transport * urgency * outward * Smooth37((speed - 2) / 2);
            double floor = model.Ground239(H36Footprint, delayed);
            double closing = Math.Max(0, Math.Sign(delayed.Roll) * delayed.RollRate);
            double predicted = floor - .40 * closing * .20;
            groundRisk = Smooth37((plan.Floor - predicted) / .04) * Smooth37((Math.Abs(delayed.Roll) - .45) / .25);
            if (!guarded) groundRisk = Smooth37((.020 - predicted) / .020);
            urgent = groundRisk > .1 || pressure > .2 || Math.Abs(delayed.RollRate) > .65 || side > 1.8;
            if (urgent) recovery!.Alerts++;
            if (plan.Blend > 0)
                blend = Blend242(speed,outward,plan.Blend);
        }
        double desiredAy = Math.Clamp(rawAy, -4.4, Math.Max(2, forceLimit));
        double speedTarget = (t.StraightKph + (t.CornerKph - t.StraightKph) * curveBlend) / 3.6;
        if (p.BrakeRate > 0 && model.Strip is null)
        {
            double corner = t.CornerKph / 3.6, straight = t.StraightKph / 3.6;
            speedTarget = Math.Min(straight, Math.Sqrt(corner * corner + 2 * p.BrakeRate * Math.Max(cornerMeters - 7, 0)));
            if (roadCurv > .013) speedTarget = Math.Min(speedTarget, corner);
        }
        double bendRisk = 0;
        if (plan != null && speed > 12)
        {
            double load = delayedForce.FrontN + delayedForce.RearN;
            double grip = delayedForce.Details238 is { } caps && load > 0
                ? (caps.FrontCapacity + caps.RearCapacity) / load : 0;
            bendRisk = Smooth37((Math.Abs(delayed.Roll) - .45) / .25);
            if (guarded && plan.Adapt > 0 && grip > 0)
                speedTarget -= plan.Adapt * Smooth37((1.57 - grip) / .10) * curveBlend;
        }
        var target = new Vec215(.035 + .045 * Smooth37((speed - speedTarget) / 4),
            t.Posture * Math.Tanh(desiredAy / 4), -.018);
        double driveRoom = Smooth37((speedTarget-speed-1)/3) * Smooth37((speed-8)/5) *
            (1-Smooth37(Math.Abs(delayed.Roll)/.48)) * (1-Smooth37(Math.Abs(outward)/2));
        if (dynamicPlan is {Traction:true})
            driveRoom = t.Foot>0 || roadCurv>.005 ? 0 :
                Smooth37((speedTarget-speed-.8)/2) * Smooth37((speed-8)/4) *
                (1-Smooth37(Math.Abs(delayed.Roll)/.48)) * Smooth37((delayedForce.FrontN/mass-1)/1.2) *
                (1-Smooth37((Math.Abs(delayedForce.RearSlip)-.28)/.18));
        if (dynamicPlan is {Forward:>0})
        {
            double prepare = Math.Max(driveRoom, Smooth37((.32-delayedForce.FrontN/(mass*Gravity216))/.20));
            target = target with { X=target.X + dynamicPlan.Forward * prepare * Smooth37((speed-4)/4) };
        }
        // Preserve the deployed-foot technique, which deliberately trades drive for slide.
        var drivePlan = t.Foot > 0 ? null : recovery?.DrivePlan;
        bool launch = drivePlan is { Launch: > 0 } && (speed < 4 || blend < 1);
        if (drivePlan is { Launch: 2 })
            target = target with { X=target.X + drivePlan.ForwardMeters * (1-Smooth37((speed-4)/4)) };
        if (technique != null)
            target = technique.Posture(target, delayed);
        double lean = p.Atlas ? AtlasLean240(atlas, speed, desiredAy, delayed, delayedForce) * t.LeanScale :
            -t.LeanScale * Math.Atan2(desiredAy, Gravity216) + .75 * target.Y;
        if (plan != null)
            lean -= Math.Sign(delayed.Roll) * plan.Unwind * groundRisk;
        long search = System.Diagnostics.Stopwatch.GetTimestamp();
        var result = Search();
        model.Timing?.Add("search", search);
        Log(rawAy, desiredAy, lean, forceLimit, result.Ay, result.Outward, speedTarget * 3.6, targetFraction, result.Command);
        return result.Command;

        (Command215 Command, double Ay, double Outward) Search()
        {
            double rollGoal = Math.Clamp(t.RollGain * (lean - delayed.Roll) - t.Damping * delayed.RollRate, -22, 22);
            double accelerationGoal = Math.Clamp(1.7 * (speedTarget - delayed.Velocity.Norm), -3.4, 4.1);
            double maximumDrive = LaunchLimit();
            if (plan != null)
                accelerationGoal -= plan.Trim * Math.Max(pressure,groundRisk);
            if (dynamicPlan != null)
                accelerationGoal += dynamicPlan.Power * driveRoom;
            // The gate is still on the previous arc. Use forecast force reserve
            // there when the bike is gathering speed well below bend pace.
            bool arc = drivePlan is { StartArc:true } && speed < t.CornerKph/3.6 &&
                Math.Abs(desiredAy) < forceLimit * .5;
            bool push = drivePlan is { Power: > 0 } && (roadCurv < .005 || arc) && !urgent &&
                delayedForce.FrontN > 0 && delayedForce.RearN > 0 && Math.Abs(delayed.Roll) < .48 &&
                speedTarget - delayed.Velocity.Norm > (ReactionSeconds216 + t.SteeringHorizon) *
                    Math.Max(0,delayedForce.Tangent + (cornerMeters < 105 ? p.BrakeRate : 0));
            if (push && drivePlan!.Power == 1)
            {
                double cap = delayedForce.Details238!.RearCapacity;
                double longitudinal = Math.Sqrt(Math.Max(0,cap*cap-delayedForce.FyRear*delayedForce.FyRear));
                accelerationGoal = Math.Min(1.7*(speedTarget-delayed.Velocity.Norm), longitudinal/mass);
            }
            double launchGas = launch ? Launch244(delayed,delayedForce,mass) : Math.Min(.70,.44+.07*speed);
            double gas = speed < 4 ? launchGas : Math.Clamp(
                .38 + .20 * accelerationGoal - .05 * (prior?.Tangent ?? 0), 0, 1);
            bool viable = push && drivePlan!.Power == 2;
            if (viable && speed >= 4) gas = 1;
            gas = Math.Min(gas, maximumDrive);
            if (dynamicPlan is {ReleaseLead:>0} && speed<5.5 && Math.Abs(delayed.Roll)>.1 &&
                delayed.Roll*delayed.Steer<0 && Math.Abs(delayed.Steer)>.2)
            {
                double sign=Math.Sign(delayed.Roll);
                var unwind=Command238(sign*.55,Math.Min(.70,.44+.07*speed),target,0);
                var released=Forecast240(model,delayed with {Active=unwind},[],.26,out _);
                if (double.IsFinite(released.Roll) && sign*(released.Roll+dynamicPlan.ReleaseLead*released.RollRate)<0)
                {
                    recovery!.Recoveries++;
                    return (unwind,0,outward);
                }
            }
            if (technique is { } low && (plan is { Blend: > 0 } ? blend <= 0 : speed < low.Until))
            {
                double emergency = plan == null ? 0 : Smooth37((Math.Abs(delayed.Roll) - .08) / .12);
                double lateralRoll = delayed.Roll + (.24 + emergency * ((plan?.Lead ?? .24) - .24)) * delayed.RollRate;
                double steer = low.Gain * lateralRoll;
                double throttle = low.Ramp ? Math.Min(.82, .44 + .07 * speed) : gas;
                if (plan is { Rescue: > 0 } && delayed.Roll * delayed.RollRate > 0)
                    throttle = Math.Min(1,throttle + emergency * plan.Rescue);
                if (dynamicPlan is {Rescue:>0} && Math.Abs(delayed.Steer)>.20 && delayed.Steer*delayed.Roll<0)
                {
                    double sign=Math.Sign(delayed.Roll);
                    var unwind = Command238(sign*.55,throttle,target,0);
                    var coast = Forecast240(model,delayed with {Active=unwind},[],.26,out _);
                    if (double.IsFinite(coast.Roll) && sign*(coast.Roll+dynamicPlan.Rescue*coast.RollRate)<0)
                    {
                        recovery!.Recoveries++;
                        return (unwind,0,outward);
                    }
                }
                return (Command238(steer, throttle, target, 0), 0, outward);
            }
            if (speed < 2 && technique is null)
                return (Command238(Math.Clamp(.7 * headingError + 1.1 * delayed.Roll + .27 * delayed.RollRate, -.14, .14),
                    gas, target, 0), 0, outward);
            double goalSlide = p.Slide * Smooth37((roadCurv - .014) / .016) * Smooth37((speed - 13) / 5);
            double foot = t.Foot * Smooth37((Math.Abs(lean) - .22) / .22);
            double horizon = plan is {Preview: > 0} && guarded && urgent && bendRisk > .5 ? plan.Preview : t.SteeringHorizon;
            if (horizon != t.SteeringHorizon) recovery!.LongReviews++;
            double maxChange = Math.Min(.28, t.SteeringHorizon * Steering217.SteeringRateRadiansPerSecond);
            double lo = Math.Max(-Steering217.MaximumSteeringRadians, delayed.Steer - maxChange);
            double hi = Math.Min(Steering217.MaximumSteeringRadians, delayed.Steer + maxChange);
            double bestCost = double.PositiveInfinity;
            var best = Command238(delayed.Steer, gas, target, foot);
            double bestAy = 0, bestOut = outward;
            double clearance = model.Ground239(H36Footprint, delayed);
            double delayedSpeed = delayed.Velocity.Norm;
            double delayHeading = Math.Atan2(delayed.Velocity.Y, delayed.Velocity.X);
            var drives = new[] { gas, Math.Max(0, gas - .25), Math.Min(1, gas + .25), goalSlide > .001 ? 1 : gas }.Select(x => Math.Min(x, maximumDrive)).Distinct();
            int proposals = plan is { Proposals: 0 } ? (!plan.Selective ? (urgent ? 9 : 6) :
                (urgent || Math.Abs(delayed.Roll) > .40 || (speed > 12 && upcoming > .01) ? 9 : 7)) : p.Proposals;
            if (plan is { ConditionalNine: true } && !guarded && speed > 12 && recovery!.GripEstimate < 1.55)
                proposals = 9;
            if (dynamicPlan != null && foot > .01) proposals=9;
            foreach (double drive in drives)
            {
                double lower = lo, upper = hi;
                for (int i = 0; i < proposals; i++)
                {
                    double steer = i == 0 ? delayed.Steer : i == 1 ? lo : i == 2 ? hi : .5 * (lower + upper);
                    long prep = System.Diagnostics.Stopwatch.GetTimestamp();
                    var command = Command238(steer, drive, target, foot);
                    model.Timing?.Add("candidate", prep);
                    var end = ForecastPath243(model, delayed with { Active = command }, [], horizon, out var f,
                        dynamicPlan != null, out var path);
                    if (!double.IsFinite(end.Roll)) continue;
                    double seconds = horizon;
                    double induced = (end.RollRate - delayed.RollRate) / seconds;
                    double g = model.Ground239(H36Footprint, end);
                    double nextGround = Math.Min(g, g + (g - clearance) * Cadence38 / seconds);
                    double hazard = Math.Max(0, .034 - nextGround) / .034;
                    double achieved = (end.Velocity.Norm - delayedSpeed) / seconds;
                    double dir = Math.Atan2(end.Velocity.Y, end.Velocity.X);
                    double averageAy = Difference38(dir, delayHeading) / seconds * delayedSpeed;
                    double futureK = Math.Max(0, roadCurv);
                    double roadHeading = road.Heading + futureK * speed * (seconds + ReactionSeconds216);
                    double endOut = end.Velocity.Dot(new Vec214(Math.Sin(roadHeading), -Math.Cos(roadHeading)));
                    double predictedRoom = pos.OuterMeters - 1.05 - (seconds + ReactionSeconds216) * Math.Max(outward, 0) -
                        Math.Pow(Math.Max(0, endOut), 2) / Math.Max(6, desiredAy * 1.47);
                    double match = (induced - rollGoal) / 9;
                    double speedError = (achieved - accelerationGoal) / 3.2;
                    double slip = Math.Max(0, Math.Abs(f.RearSlip) - .16 - .25 * goalSlide) / .26;
                    double change = (steer - delayed.Steer) / .22;
                    double lateralCost = Math.Pow((averageAy - desiredAy) / 6, 2) +
                        .35 * Math.Pow((endOut - .20 * -lateral) / 2.2, 2) +
                        2 * Math.Pow(Math.Max(0, .55 - predictedRoom), 2) +
                        .08 * Math.Pow(end.RollRate, 2) - .06 * achieved;
                    double powered = goalSlide * (1.3 * Math.Pow((Math.Abs(f.RearSlip) - .15) / .18, 2) - .40 * drive);
                    double value = match * match + .38 * speedError * speedError + .08 * slip * slip +
                        .07 * change * change + 8 * hazard * hazard + p.PreviewCost * lateralCost + powered;
                    if (drivePlan is { OmitSpin:true })
                        value -= .08 * slip * slip;
                    if (viable)
                    {
                        // Replace speed matching and ratio cost by useful measured
                        // speed gain. Extra wheel speed alone brings no reward.
                        value = match*match + .07*change*change + 8*hazard*hazard +
                            p.PreviewCost*lateralCost - achieved/3.2 +
                            Risk244(path.MinFront/(mass*Gravity216),path.RearAtMin,path.MaxAir,
                                path.MaxGap,end.Extra!.Value.PitchRate,path.MaxRate);
                    }
                    if (plan != null && guarded)
                        value += plan.SteeringCost * bendRisk * (steer * steer + .25 * change * change * .0484);
                    if (dynamicPlan != null)
                    {
                        if (path.MaxAir > end.FrontAirSeconds + .01 || path.MaxRate > Math.Abs(end.RollRate)+.5)
                            recovery!.BlindSpots++;
                        value += Risk243(dynamicPlan,path,end,g);
                    }
                    if (recovery?.Costs != null && double.IsFinite(value))
                        recovery.Costs.Add(new(s.Time, steer, drive, value, averageAy, endOut, nextGround));
                    if (double.IsFinite(value) && value < bestCost)
                        (bestCost, best, bestAy, bestOut) = (value, command, averageAy, endOut);
                    if (i >= 3)
                    {
                        if (induced > rollGoal) upper = steer; else lower = steer;
                    }
                }
            }
            if (plan != null)
            {
                if (!double.IsFinite(bestCost))
                {
                    recovery!.Fallbacks++;
                    return (Command238(-6 * (delayed.Roll + .24 * delayed.RollRate), 0, target, foot), 0, outward);
                }
                if (blend < 1)
                {
                    var balance = Command238(-6 * (delayed.Roll + .24 * delayed.RollRate), launchGas,target,0);
                    best = Command238(balance.Bike.SteeringRadians * (1-blend) + best.Bike.SteeringRadians * blend,
                        balance.Bike.Drive * (1-blend) + best.Bike.Drive * blend,target,foot);
                    if (dynamicPlan != null)
                    {
                        recovery!.BlendChecks++;
                        var response=ForecastPath243(model,delayed with {Active=best},[],horizon,out _,true,out var path);
                        if (!double.IsFinite(response.Roll) || path.MaxAir>.16 || path.Ground<.015 || Math.Abs(response.RollRate)>1.1)
                        {
                            recovery.BlendRejected++;
                            best=Command238(-6*(delayed.Roll+.24*delayed.RollRate),Math.Min(.5,gas),target,foot);
                        }
                    }
                }
            }
            return (best, bestAy, bestOut);
        }

        double LaunchLimit() => p.LaunchCeiling <= 0 ? 1 : p.LaunchCeiling + (1 - p.LaunchCeiling) *
            Smooth37((s.Velocity.Norm - 5) / 4);

        void Log(double raw, double requested, double leanRef, double limit, double predicted, double nextOut, double speedRef,
            double fraction, Command215 command)
        {
            if (log is null) return;
            var physical = model.Strip?.Position(road) ?? Frame.PhysicalPosition(road);
            var f = prior.GetValueOrDefault();
            var cap = f.Details238;
            static double Use(double x, double y, double k) => k > 0 ? Math.Sqrt(x * x + y * y) / k : 0;
            var v = s.Velocity;
            var pending = tape.Skip(s.Next).ToArray();
            log.Add(new(s.Time, station, raw, requested, f.Curvature * v.Dot(v), leanRef, s.Roll, s.RollRate, model.Angular239(s),
                s.Yaw, Math.Atan2(v.Y, v.X), s.Rider.Y, f.Rotation?.BootNormal ?? 0,
                f.FrontN, f.RearN, Use(f.FxFront, f.FyFront, cap?.FrontCapacity ?? 0), Use(f.FxRear, f.FyRear, cap?.RearCapacity ?? 0),
                model.Ground239(H36Footprint, s), physical.OuterMeters,
                v.Dot(new Vec214(Math.Sin(road.Heading), -Math.Cos(road.Heading))), limit, predicted, nextOut,
                speedRef, fraction, tape.Length, pending, s.Active, command));
        }
    }

    internal static StateR Forecast240(ReducedPlant236 model, StateR s, Activation215[] tape, double duration, out ForceR last)
        => ForecastPath243(model,s,tape,duration,out last,false,out _);

    private static StateR ForecastPath243(ReducedPlant236 model, StateR s, Activation215[] tape, double duration, out ForceR last,
        bool monitor, out Path243 path)
    {
        path=new Path243 { Ground=1, MinFront=double.PositiveInfinity };
        long forecast = System.Diagnostics.Stopwatch.GetTimestamp();
        last = default;
        double end = s.Time + duration;
        while (s.Time < end - 1e-10)
        {
            ReducedPlant236.Step step;
            try { step = model.Advance(s, tape, Math.Min(.018, end - s.Time)); }
            catch (InvalidOperationException e) when (e.Message == "thin-ring geometry envelope")
            {
                return s with { Roll = double.NaN };
            }
            if (model.Timing is { } profile) profile.ForecastSteps++;
            s = step.After;
            last = step.Forces;
            if (monitor)
            {
                if (last.FrontN < path.MinFront || last.FrontN == path.MinFront && last.RearN < path.RearAtMin)
                    (path.MinFront,path.RearAtMin) = (last.FrontN,last.RearN);
                path.MaxAir=Math.Max(path.MaxAir,s.FrontAirSeconds);
                path.MaxGap=Math.Max(path.MaxGap,last.Rotation!.FrontGap);
                path.MaxRate=Math.Max(path.MaxRate,Math.Abs(s.RollRate));
                if (Math.Abs(s.Roll)>.80 && Math.Abs(s.RollRate)>.45)
                    path.Ground=Math.Min(path.Ground,model.Ground239(H36Footprint,s));
            }
            if (!double.IsFinite(s.Roll + s.Velocity.Norm) || Math.Abs(s.Roll) > 1.15 || Math.Abs(s.Pitch) > .65)
                return s with { Roll = double.NaN };
        }
        model.Timing?.Add(tape.Length == 0 && duration != ReactionSeconds216 ? "proposalForecast" : "delayForecast", forecast);
        return s;
    }
}
