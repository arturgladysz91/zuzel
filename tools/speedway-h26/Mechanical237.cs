using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Mechanical237(string Id, Tape48 Tape, Forces215? Last, double Seconds, bool Standing, string Dataset,
        (double Mesh, string Digest)[] Historical);
    private sealed record Error237(double Maximum, double Integral, double RootMeanSquare);
    private sealed record Response237(double Time, double C, double R, double YawC, double YawR, double RollRateC,
        double RollRateR, double YawRateC, double YawRateR, double CurvatureC, double CurvatureR,
        double DirectionC, double DirectionR, double FrontC, double FrontR, double RearSlipC, double RearSlipR,
        double RearSideC, double RearSideR);
    private sealed record MechanicalResult237(string Case, string Variant, double Mesh, double CSeconds, double RSeconds,
        string Stop, double? FirstRollError, Response237[] AfterRequest, Response237[] AfterActivation,
        Dictionary<string, Error237> Errors, double CBootImpulse, double RBootImpulse, double CPeakBoot, double RPeakBoot,
        double CEndKph, double REndKph, double RPeakKph, bool Complete, string Digest, Cost236 Cost);

    private static void Mechanics237(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var p = new ReducedPlant236.Parameters(Grip236(g.Base.Mass), lab.Fixture.Ratio,
            SteeringRate: Steering217.SteeringRateRadiansPerSecond);
        var seat = NominalSupport216.SeatedReference(g, Gravity216);
        var models = new (string Name, ReducedPlant236.Variant237? Variant)[]
        { ("R0", null), ("R1", new("R1")), ("R2", new("R2", Coupled: true)),
          ("R3", new("R3", Heave: true)), ("R4", new("R4", Boot: true)),
          ("R5", new("R5", Coupled: true, Heave: true)), ("R5-boot", new("R5-boot", Coupled: true, Heave: true, Boot: true)) };
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window;
        var archive = Read199<JsonElement>(Source237(lab, "reduced/matched-mechanics.json.gz"));
        var published = archive.GetProperty("Validation").EnumerateArray().Select(v =>
        {
            var c = v.GetProperty("C");
            var tape = c.GetProperty("Tape").Deserialize<Tape48>(Json)!;
            var histories = v.GetProperty("R").EnumerateArray().Select(r => (r.GetProperty("Mesh").GetDouble(),
                r.GetProperty("Digest").GetString()!)).ToArray();
            return new Mechanical237(v.GetProperty("Name").GetString()!, tape,
                v.GetProperty("LastForces").Deserialize<Forces215>(Json), v.GetProperty("Seconds").GetDouble(),
                v.GetProperty("Standing").GetBoolean(), "historical", histories);
        }).ToArray();
        var improved = Load236(lab, "B-root-2-08", Source237(lab, "exact/B-root/B-root-2-08.json.gz"), g);
        var nominal = Nominal236(lab);
        var high = HighSource236(lab, 110);
        var held = new List<Mechanical237>();
        AddHeld(nominal, w.Exit + 27, "held-straight", 1.15);
        AddHeld(improved, w.NextExit - 13, "held-exit", 1.05);
        AddHeld(improved, w.NextExit + 8, "held-accelerating", .72);
        AddHeld(improved, w.Entry + 36, "held-curve", 1.45);
        var nv = nominal.Replay.Motion.Flight;
        int bootReview = Reviews48(nominal.Replay, nominal.Tape.Clock).Where(i => nv.Distances[i] > w.Entry + 9 &&
            nv.Distances[i] < w.NextExit - 18).MaxBy(i => nv.Steps[i].Forces.LeftFoot?.Force.Z ?? 0);
        AddHeld(nominal, nv.Distances[bootReview], "held-boot-load", .75);
        var perturb = ReviewAt236(high, HighRoot236(lab, 110));
        AddPulse(perturb, "held-reverse-steer", -.009, .014, .80);
        AddPulse(perturb, "held-reverse-opposed", .009, -.014, .80);

        var cases = published.Concat(held).ToArray();
        var measurements = new List<MechanicalResult237>();
        var clocks = new[] { .005, .010, .020 };
        foreach (var item in cases)
        {
            var tape = item.Tape;
            var start = new Start47(tape.Seed, Prefix234(tape, tape.Seed.State.Time), tape.Clock, item.Last, tape.Clock.Review!.Anchor!.Value);
            var proofC = item.Standing ? Shoot236(lab, g, start, tape.Clock, item.Id, tape.Tape, allowStandingLaunch: true)
                : Replay48(lab, g, tape);
            if (!SameMotion46(tape.Expected, Digest46(lab, g, tape.Clock, proofC)))
                throw new InvalidDataException($"C replay changed for {item.Id}.");
            var cf = proofC.Motion.Flight;
            var traceC = RecordC236(lab, g, cf, tape.Seed, w, 1).Profile;
            var snapshot = MapAudit(tape.Seed.State, tape.Tape, item.Last);
            var audit = new List<object>();
            foreach (var x in models)
            {
                var plant = new ReducedPlant236(g, seat, lab.Fixture.Release, p, x.Variant);
                var state = plant.Map(g, tape.Seed.State, item.Last);
                var patch = plant.ContactSnapshot(state);
                var firstR = plant.Advance(state, tape.Tape, .00010);
                var receipts = new List<object>();
                foreach (double mesh in clocks)
                {
                    var r = RunReduced236(lab, plant, state, tape.Seed.Distance, tape.Tape, mesh, state.Time + item.Seconds, null);
                    var replay = RunReduced236(lab, plant, state, tape.Seed.Distance, r.Commands, mesh, state.Time + item.Seconds, null);
                    if (replay.Digest != r.Digest || replay.End != r.End ||
                        replay.MinimumGround != r.MinimumGround || replay.MinimumBoundary != r.MinimumBoundary)
                        throw new InvalidDataException("R command-only replay drift.");
                    if (x.Name == "R0" && item.Historical.Length != 0 &&
                        item.Historical.Single(z => z.Mesh == mesh).Digest != r.Digest)
                        throw new InvalidDataException($"Frozen R0 changed on {item.Id} at {mesh}.");
                    var match = Responses(traceC, r.Motion, tape.Seed.State.Time);
                    var end = r.End.Time - state.Time;
                    double cSeconds = cf.Final.State.Time - tape.Seed.State.Time;
                    var row = new MechanicalResult237(item.Id, x.Name, mesh, cSeconds, end, r.Stop,
                        match.FirstOrDefault(e => Math.Abs(e.C - e.R) > Math.PI / 36)?.Time,
                        AtCheck(match, 0), AtCheck(match, ReactionSeconds216), Errors(match),
                        traceC.Sum(z => z.Step * z.BootNormal), r.Motion.Sum(z => z.Step * z.BootNormal),
                        traceC.Select(z => z.BootNormal).DefaultIfEmpty().Max(), r.Motion.Select(z => z.BootNormal).DefaultIfEmpty().Max(),
                        Speed38(cf.Final.State, g), r.End.Velocity.Norm * 3.6,
                        r.Motion.Select(z => z.Kph).DefaultIfEmpty(state.Velocity.Norm * 3.6).Max(),
                        Math.Min(cSeconds, end) >= item.Seconds - 1e-8, r.Digest, r.Cost);
                    measurements.Add(row);
                    receipts.Add(new { Row = row, CommandOnly = true, Replayed = replay.Digest, r.Initial, r.End,
                        r.MinimumBoundary, r.MinimumGround, r.FinalForces, r.Energy,
                        Profile = mesh == .010 ? r.Motion : r.Motion.Where((_, idx) => idx % 4 == 0).ToArray() });
                }
                audit.Add(new { x.Name, State = state, AtState = patch, First = firstR.Forces, FirstAccepted = firstR.After,
                    PositionError = (plant.Footprint(state).Center - tape.Seed.State.Center).Norm,
                    AngularVelocityError = (patch.W - snapshot.AngularVelocity).Norm,
                    FrontVelocityError = (patch.Front.Velocity - snapshot.Front.Velocity).Norm,
                    RearVelocityError = (patch.Rear.Velocity - snapshot.Rear.Velocity).Norm, Receipts = receipts });
            }
            Save(Path.Combine(output, item.Id + ".json.gz"), new { item.Id, item.Dataset, item.Seconds, item.Standing, item.Last,
                Tape = tape, C = new { Exact = true, CommandOnly = true, Snapshot = snapshot,
                    Replayed = Digest46(lab, g, tape.Clock, proofC), Profile = traceC, cf.Stop }, Variants = audit }, true);
            Console.WriteLine($"{item.Id}: exact C and {models.Length} R variants");
        }

        // A physically matched half-second turn and accepted powered slide are
        // prerequisites for spending simulation on reduced-plant race search.
        var gates = models.Select(x =>
        {
            var relevant = measurements.Where(m => m.Variant == x.Name && m.Mesh == .010).ToArray();
            var steer = relevant.Where(m => m.Case is "negative-countersteer" or "positive-steer-pair" ||
                m.Case.StartsWith("held-reverse")).ToArray();
            var slide = relevant.Single(m => m.Case == "established-powered-slide");
            bool turn = steer.All(m => m.Complete && m.Errors["Roll"].Maximum <= Math.PI / 36);
            bool established = slide.Complete && slide.Errors["Roll"].Maximum <= Math.PI / 36;
            return new { x.Name, Turn = turn, Powered = established, Gate = turn && established };
        }).ToArray();
        Save(Path.Combine(output, "mechanical-results.json"), new { Models = models.Select(x => new { x.Name, x.Variant }),
            Gates = gates, Results = measurements, Cases = cases.Select(x => new { x.Id, x.Dataset }) });
        Benchmark237(lab, g, seat, p, models, cases, w, output);
        var passed = gates.FirstOrDefault(x => x.Gate);
        if (passed is not null)
        {
            var m = models.Single(x => x.Name == passed.Name);
            var plant = new ReducedPlant236(g, seat, lab.Fixture.Release, p, m.Variant);
            var from = held.Single(s => s.Id == "held-curve");
            var root = from.Tape.Seed;
            var initial = plant.Map(g, root.State, from.Last);
            var queue = Prefix234(from.Tape, root.State.Time);
            var tune = new Feedback236(.65, 20, .58, 15, 5, 1, .95, .16);
            var run = RunReduced236(lab, plant, initial, root.Distance, queue, .010, initial.Time + 12, w.Finish,
                from.Tape.Clock.Review!.Anchor!.Value, (s, station, road, f) => FeedbackAction236(s, station, road, f, tune, g, p));
            var proof = RunReduced236(lab, plant, initial, root.Distance, run.Commands, .010, initial.Time + 12, w.Finish,
                from.Tape.Clock.Review!.Anchor!.Value);
            if (proof.Digest != run.Digest) throw new InvalidDataException("Reduced bend replay mismatch.");
            Save(Path.Combine(output, "reduced-bend.json.gz"), new { passed.Name, Root = root, run, CommandOnly = true,
                Exact = true, Replayed = proof.Digest }, true);
        }

        void AddHeld(SourceMotion236 source, double station, string name, double time)
        {
            var f = source.Replay.Motion.Flight;
            int k = Reviews48(source.Replay, source.Tape.Clock).MinBy(i => Math.Abs(f.Distances[i] - station));
            var at = AtReview48(source.Replay, source.Tape.Clock, k);
            var clock = End229(at.Clock, at.Seed.State.Time + time);
            var queue = source.Tape.Tape.Where(q => q.Requested <= at.Seed.State.Time + time + 1e-10).ToArray();
            var run = Shoot236(lab, g, at, clock, name, queue);
            held.Add(new(name, Capture229(lab, g, name, clock, run), at.Last, time, false, "independent", []));
        }

        void AddPulse(Start47 at, string name, double first, double follow, double time)
        {
            var c = at.Seed.State.Command;
            double start = at.Seed.State.Time;
            var queue = new List<Activation215>(at.Queue);
            queue.Add(new(start, start + ReactionSeconds216, c with
            { Bike = new((float)Math.Clamp(c.Bike.SteeringRadians + first, -.37, .37), .30f) }));
            queue.Add(new(start + .12, start + .12 + ReactionSeconds216, c with
            { Bike = new((float)Math.Clamp(c.Bike.SteeringRadians + follow, -.37, .37), .30f) }));
            var clock = End229(at.Clock, start + time);
            var trial = Shoot236(lab, g, at, clock, name, queue.ToArray());
            held.Add(new(name, Capture229(lab, g, name, clock, trial), at.Last, time, false, "independent", []));
        }

        Snapshot237 MapAudit(State215 s, Activation215[] commands, Forces215? previous)
        {
            var m = g.Motion(s);
            var q = RollDynamics237.FromWorld(s.Pose.Yaw, s.Pose.Pitch, m.WorldRate);
            var world = RollDynamics237.ToWorld(s.Pose.Yaw, s.Pose.Pitch, q);
            double steering = Math.Abs(s.Steer - s.Command.Bike.SteeringRadians) > 1e-10
                ? Math.CopySign(Steering217.SteeringRateRadiansPerSecond, s.Command.Bike.SteeringRadians - s.Steer) : 0;
            var wheelFront = g.Contact(s, m, true, 0);
            var wheelRear = g.Contact(s, m, false, 0);
            var step = lab.Engine(g).Step(s, commands, .00010);
            var f = step.Forces;
            var qp = step.Midpoint.Pose;
            var rate = g.Motion(step.Midpoint).BodyRate;
            var roll = (RollRate36(step.After, g.Motion(step.After).BodyRate) - RollRate36(step.Before, g.Motion(step.Before).BodyRate)) / step.Plan.Duration;
            double axleRear = step.Midpoint.Wheel, axleCrank = step.Midpoint.Crank;
            return new(s, wheelFront, wheelRear, m.WorldRate, q, (world - m.WorldRate).Norm, steering, previous,
                f, roll, step.AngularAcceleration, step.RollPitchYawMoment, f.Front.Patch.Arm.Cross(f.Front.Patch.Side * f.Front.Lateral),
                f.Rear.Patch.Arm.Cross(f.Rear.Patch.Side * f.Rear.Lateral),
                f.Front.Patch.Arm.Cross(Vec215.Up * f.Front.Normal) + f.Rear.Patch.Arm.Cross(Vec215.Up * f.Rear.Normal),
                f.LeftFoot is { } foot ? foot.Arm.Cross(foot.Force) : default, Vec215.Up * -0.0, default,
                qp.Apply(rate.Cross(Vec215.Left * axleRear)), qp.Apply(rate.Cross(Vec215.Left * axleCrank)));
        }
    }

    private sealed record Snapshot237(State215 Root, Patch215 Front, Patch215 Rear, Vec215 AngularVelocity,
        RollDynamics237.Rates EulerRates, double RoundTripError, double InitialSteerRate, Forces215? Previous,
        Forces215 FirstForces, double FirstRollAcceleration, Vec215 AngularAcceleration, Vec215 TotalMoment,
        Vec215 FrontLateralMoment, Vec215 RearLateralMoment, Vec215 VerticalMoment, Vec215 BootMoment,
        Vec215 GravityMomentAboutCom, Vec215 FrontRotorGyro, Vec215 RearRotorGyro, Vec215 CrankGyro);

    private static Response237[] Responses(Motion236[] c, Motion236[] r, double origin)
    {
        if (c.Length == 0 || r.Length == 0) return [];
        int k = 0;
        var samples = new List<Response237>();
        foreach (var a in r)
        {
            if (a.Time > c[^1].Time + 1e-9) break;
            while (k + 1 < c.Length && c[k + 1].Time < a.Time - 1e-10) k++;
            var b = c[k];
            var d = c[Math.Min(k + 1, c.Length - 1)];
            double t = Math.Clamp((a.Time - b.Time) / Math.Max(1e-11, d.Time - b.Time), 0, 1);
            double L(Func<Motion236, double> f) => f(b) + (f(d) - f(b)) * t;
            double Angle(Func<Motion236, double> f) => f(b) + Difference38(f(d), f(b)) * t;
            samples.Add(new(a.Time - origin, L(z => z.Roll), a.Roll, Angle(z => z.Heading), a.Heading, L(z => z.RollRate),
                a.RollRate, L(z => z.YawRate), a.YawRate, L(z => z.Curvature), a.Curvature, Angle(z => z.Direction), a.Direction,
                L(z => z.FrontNormal), a.FrontNormal, L(z => z.RearSlip), a.RearSlip, L(z => z.RearSlipAngle), a.RearSlipAngle));
        }
        return samples.ToArray();
    }

    private static Response237[] AtCheck(Response237[] rows, double offset)
    {
        if (rows.Length == 0) return [];
        return new[] { .020, .050, .100, .200, .500 }.Select(d => d + offset)
            .Where(s => s <= rows[^1].Time + 1e-8).Select(s => rows.MinBy(r => Math.Abs(r.Time - s))!).ToArray();
    }

    private static Dictionary<string, Error237> Errors(Response237[] rows)
    {
        Error237 Compute(Func<Response237, double> f)
        {
            if (rows.Length == 0) return new(0, 0, 0);
            double duration = rows[^1].Time;
            double previousTime = 0;
            double integrated = 0, square = 0, max = 0;
            foreach (var s in rows)
            {
                double d = Math.Abs(f(s)), dt = s.Time - previousTime;
                max = Math.Max(max, d);
                integrated += d * dt;
                square += d * d * dt;
                previousTime = s.Time;
            }
            return new(max, integrated, duration > 0 ? Math.Sqrt(square / duration) : 0);
        }
        return new()
        {
            ["Roll"] = Compute(x => x.R - x.C), ["Yaw"] = Compute(x => Difference38(x.YawR, x.YawC)),
            ["RollRate"] = Compute(x => x.RollRateR - x.RollRateC), ["YawRate"] = Compute(x => x.YawRateR - x.YawRateC),
            ["Curvature"] = Compute(x => x.CurvatureR - x.CurvatureC), ["Direction"] = Compute(x => Difference38(x.DirectionR, x.DirectionC)),
            ["FrontNormal"] = Compute(x => x.FrontR - x.FrontC), ["RearLongitudinalSlip"] = Compute(x => x.RearSlipR - x.RearSlipC),
            ["RearLateralSlip"] = Compute(x => x.RearSideR - x.RearSideC)
        };
    }
}
