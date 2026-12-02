using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static readonly string[] Recovery229 = ["recovery-01", "recovery-21", "recovery-47", "recovery-49"];

    private static void Slide229(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        var g = lab.Geometry(true);
        switch (arguments.FirstOrDefault())
        {
            case "references": Reference229(lab, g, output, arguments.Skip(1).ToArray()); break;
            case "screen": ScreenSlide229(lab, g, output, arguments.Skip(1).ToArray()); break;
            case "linked": Linked229(lab, g, output, arguments.Skip(1).ToArray()); break;
            case "refine": RefineSlide229(lab, g, output); break;
            case "autonomy": Autonomous229(lab, g, output, arguments.Skip(1).ToArray()); break;
            case "audit": AuditSlide229(lab, g, output); break;
            case "verify":
                foreach (string path in arguments.Skip(1).Where(x => x != "--states"))
                {
                    var archive = Read199<JsonElement>(path);
                    var trace = (archive.TryGetProperty("Tape", out var tape) && tape.ValueKind == JsonValueKind.Object
                        ? tape : archive).Deserialize<Tape48>(Json)!;
                    var run = Replay48(lab, g, trace);
                    Save(Path.Combine(output, trace.Name + ".verified.json"),
                        new { trace.Name, Exact = true, CommandOnly = true, Replayed = Digest46(lab, g, trace.Clock, run) });
                    if (arguments.Contains("--states"))
                    {
                        var f = run.Motion.Flight;
                        Save(Path.Combine(output, trace.Name + ".states.json.gz"), new { trace.Seed,
                            Accepted = f.Steps.Select((r, i) => new { r.Before, r.After, Station = f.Distances[i] }),
                            Rejected = DescribeRejection45(g, run.Rejected) }, true);
                    }
                }
                break;
            default: throw new ArgumentException("Use references, screen, linked, refine, autonomy, audit or verify.");
        }
    }

    private static TrialArchive48 Original229(Lab38 lab, string folder, string id) =>
        Read199<TrialArchive48>(Source46(lab, 228, $"{folder}-tapes/{id}.json.gz"));

    private static void Reference229(Lab38 lab, Geometry215 g, string output, string[] selected)
    {
        var cases = Recovery229.Select(id => Original229(lab, "recovery", id).Tape)
            .Concat([Original229(lab, "turn-in", "turn-120-08").Tape, Original229(lab, "linked", "linked-41").Tape,
                AsTape48("fast-straight", FastExit48(lab).Diagnostic), AsTape48("autonomous-refine-10", Autonomous48(lab))]);
        var rolling = new[] { "held-A", "held-B", "held-C", "held-D", "periodic-original-switch", "periodic-earlier-preparation" }
            .Select(name => Read199<JsonElement>(Source46(lab, 228, name + ".json.gz"))
                .GetProperty("Tape").Deserialize<Tape48>(Json)!);
        foreach (var trace in cases.Concat(rolling).Where(t => selected.Length == 0 || selected.Contains(t.Name)))
        {
            var replay = Replay48(lab, g, trace, schedule: true);
            var f = replay.Motion.Flight;
            Save(Path.Combine(output, trace.Name + ".json.gz"), new
            {
                trace.Name, Exact = true, trace.Trial, trace.Expected,
                Actual = Digest46(lab, g, trace.Clock, replay), f.Boundary, f.Ground, f.Stop,
                Profile = ProfileLine47(lab, g, replay, 8), Balance = Balance46(f, g)
            }, true);
            Console.WriteLine($"{trace.Name}: {f.Final.Distance:F3} m, exact");
        }
    }

    private static ClockPlan46 End229(ClockPlan46 clock, double time, double? station = null) =>
        clock with { EndTick = Clock46.Tick(time), RawEnd = time, FinishMeters = station };

    private static Tape48 Capture229(Lab38 lab, Geometry215 g, string id, ClockPlan46 clock, CanonicalRun46 run) =>
        new(id, run.Motion.Seed, clock, run.Motion.Tape, Digest46(lab, g, clock, run), run.Schedule, ControllerStop46(run));

    private sealed record Work229(double Seconds, double? Along, double? Inward, double EngineJ, double EngineDragJ,
        double AeroJ, double BaseResistanceJ, double FrontSlipJ, double RearLateralJ, double RearLongitudinalJ,
        double ClutchJ, double TransmissionJ, double BearingJ, double NormalJ, double SupportJ, double BootLossJ,
        double BootStopJ, double FrontRelaxationJ, double SteeringJ, double RiderJ, double EnergyChangeJ, double ResidualJ,
        double TranslationChangeJ, double CrankChangeJ, double WheelChangeJ, double NegativeAndInwardSeconds);

    private static Work229 Ledger229(Geometry215 g, Step215[] rows, double ratio, double efficiency)
    {
        if (rows.Length == 0) return new(0, null, null, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var first = rows[0].Before;
        var last = rows[^1].After;
        double seconds = rows.Sum(Duration215);
        double sum(Func<Step215, double> rate) => rows.Sum(r => Duration215(r) * rate(r));
        double translated(State215 s) => .5 * s.Momentum.Plane.Dot(s.Momentum.Plane) / g.Base.Mass;
        double aero(Step215 r)
        {
            double speed = r.Midpoint.Momentum.Plane.Norm / g.Base.Mass;
            return -r.Forces.Drag.Dot(r.Midpoint.Momentum / g.Base.Mass) *
                (.2 * speed * speed / (40 + .2 * speed * speed));
        }
        double along(Step215 r) => (Speed38(r.After, g) - Speed38(r.Before, g)) / (3.6 * Duration215(r));
        double gearLoss(Step215 r)
        {
            double torque = r.Forces.NetEngineTorque - r.Forces.CrankDerivative;
            return torque * ratio * (1 - (torque >= 0 ? efficiency : 1 / efficiency)) * RelativeSpin229(g, r.Midpoint, false);
        }
        double transmission = sum(gearLoss);
        return new(seconds, (Speed38(last, g) - Speed38(first, g)) / (3.6 * seconds), sum(r => Inward229(g, r)) / seconds,
            sum(r => r.Forces.EnginePower), sum(r => r.Forces.EngineLoss), sum(aero),
            sum(r => -r.Forces.Drag.Dot(r.Midpoint.Momentum / g.Base.Mass) - aero(r)),
            sum(r => g.FrontContact.Enabled ? r.Forces.FrontResponse.ContactLossWatts : -r.Forces.Front.Force.Plane.Dot(r.Forces.Front.Patch.Velocity.Plane)),
            sum(r => -r.Forces.Rear.Lateral * r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Side)),
            sum(r => r.Forces.Rear.Longitudinal * RearSlip229(g, r)),
            sum(r => r.Forces.TransmissionLoss) - transmission, transmission, sum(r => r.Forces.BearingLoss),
            sum(r => r.Forces.Front.NormalLoss + r.Forces.Rear.NormalLoss), sum(r => r.Forces.PassiveSupport?.Loss ?? 0),
            sum(r => r.Forces.LeftFoot?.Contact.Dissipation ?? 0), sum(r => r.Forces.LeftFoot?.StopLoss ?? 0),
            sum(r => r.Forces.FrontResponse.RelaxationLossWatts), sum(r => r.Forces.SteeringPower), sum(r => r.ActuatorPower),
            rows[^1].EnergyAfter - rows[0].EnergyBefore, rows.Sum(r => r.EnergyResidual), translated(last) - translated(first),
            (last.Crank * last.Crank - first.Crank * first.Crank) / (2 * g.Base.CrankInertia),
            (last.Wheel * last.Wheel - first.Wheel * first.Wheel) / (2 * g.Base.WheelInertia),
            sum(r => along(r) < 0 && Inward229(g, r) > 0 ? 1 : 0));
    }

    private static double RelativeSpin229(Geometry215 g, State215 s, bool crank) =>
        (crank ? s.Crank / g.Base.CrankInertia : s.Wheel / g.Base.WheelInertia) - g.Motion(s).BodyRate.Y;

    private static double RearSlip229(Geometry215 g, Step215 r) => g.Base.Radius * RelativeSpin229(g, r.Midpoint, false) -
        r.Forces.Rear.Patch.Velocity.Dot(r.Forces.Rear.Patch.Forward);

    private static object Samples229(Geometry215 g, Step215[] steps, double ratio, double efficiency) =>
        steps.Where((_, i) => i % 8 == 0).Select(r =>
        {
            var s = r.Midpoint;
            var f = r.Forces;
            var torque = f.NetEngineTorque - f.CrankDerivative;
            double wheel = RelativeSpin229(g, s, false);
            double crank = RelativeSpin229(g, s, true);
            return new { s.Time, s.Center.X, s.Center.Y, Kph = Speed38(s, g), s.Command.Bike.Drive,
                RearSlipMps = RearSlip229(g, r), f.RearSlip, RearWheelRadPerS = wheel, CrankRadPerS = crank,
                RearWheelJ = s.Wheel * s.Wheel / (2 * g.Base.WheelInertia), CrankJ = s.Crank * s.Crank / (2 * g.Base.CrankInertia),
                f.NetEngineTorque, ClutchTorque = torque, AxleTorque = torque * ratio * (torque >= 0 ? efficiency : 1 / efficiency),
                GrossCombustionTorque = f.EnginePower / crank, EngineDragTorque = f.EngineLoss / crank,
                RearFx = f.Rear.Longitudinal, RearFy = f.Rear.Lateral, FrontFx = f.Front.Longitudinal, FrontFy = f.Front.Lateral,
                f.Drag, BootForce = f.LeftFoot?.Force, BootGeneralizedPower = f.LeftFoot is { } leg ? leg.GroundGeneralizedForce * leg.Rate : 0 };
        }).ToArray();
}
