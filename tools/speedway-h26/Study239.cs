using System.Text.Json;
using SharedWorldSpeedway;
using StateR = SpeedwayHandling.ReducedPlant236.State;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static readonly ReducedPlant236.Variant237[] Plants239 =
    [
        Boot238 with { SharedGeometry = true, Diagnostics238 = true },
        Variant238("pitch-heave") with { SharedGeometry = true, Diagnostics238 = true },
        Variant238("pitch-heave") with { Id = "coupled-three-axis", CoupledPitch239 = true, SharedGeometry = true, Diagnostics238 = true },
        Variant238("pitch-heave") with { Id = "free-rider", CoupledPitch239 = true, FreeRider239 = true, SharedGeometry = true, Diagnostics238 = true },
        Variant238("pitch-heave") with { Id = "rider-pads", CoupledPitch239 = true, FreeRider239 = true, Pads239 = true, SharedGeometry = true, Diagnostics238 = true }
    ];

    private sealed record RejectedStep239(ReducedPlant236.Step Step, double Station,
        (double Boundary, double Outer, double Ground) Before, (double Boundary, double Outer, double Ground) After,
        double SweptGround, double SweptBoundary, double GroundTransport);
    private sealed record GroundFailure239(double Time, double Station, string Part, double LastStatic,
        double RejectedStatic, double SampledMin, double SweptGround, double TightGround, double GroundTransport, double Roll, double RollRate,
        double Pitch, double PitchRate, double Height, double HeaveRate, double YawRate, Vec215 Rider, Vec215 RiderRate,
        Vec215 AngularMomentum, double FrontGap, double RearGap, double BootGap, double FootExtension, Vec215 BootForce, Vec215 BootArm,
        double Drive, double Steer, double FrontN, double RearN, double BootN, double RollAccel, double YawAccel,
        double FlatPitchDelta, double StaticHeightDelta, double RiderShiftDelta);

    private static void Study239(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "audit": Audit239(lab, output); break;
            case "equilibria": Equilibria239(lab, output); break;
            case "handling": Handling239(lab, output); break;
            case "bend": Bend239(lab, output, arguments.Skip(1).ToArray()); break;
            case "references": References239(lab, output); break;
            case "knots": KnotsSearch239(lab, output); break;
            case "bands" when arguments.Length == 2: SpeedBands239(lab, output, arguments[1]); break;
            case "progress" when arguments.Length == 2: Progress239(lab, output, arguments[1]); break;
            case "replay" when arguments.Length == 2: Replay239(lab, arguments[1]); break;
            default: throw new ArgumentException("Expected audit, references, equilibria, handling, bend, knots, bands <archive>, progress <archive> or replay <archive>.");
        }
    }

    private static GroundFailure239 Failure239(ReducedPlant236 model, RejectedStep239 rejection)
    {
        var step = rejection.Step;
        var a = step.Before;
        var s = step.After;
        var (part, bottom) = model.LowestHardPart(H36Footprint, s);
        var f = step.Forces;
        var ext = s.Extra.GetValueOrDefault();
        double minimum = Math.Min(rejection.Before.Ground, bottom);
        // Probe the same rejected transport, without allowing the rider to advance.
        for (int i = 1; i < 8; i++)
        {
            double u = i / 8d;
            var middle = s with { Roll = a.Roll + u * (s.Roll - a.Roll), Pitch = a.Pitch + u * (s.Pitch - a.Pitch),
                Steer = a.Steer + u * (s.Steer - a.Steer), Rider = a.Rider + (s.Rider - a.Rider) * u,
                Extra = s.Extra is { } e && a.Extra is { } ea ? e with { Height = ea.Height + u * (e.Height - ea.Height) } : s.Extra };
            minimum = Math.Min(minimum, model.Ground239(H36Footprint, middle));
        }
        double flat = model.Ground239(H36Footprint, s with { Pitch = 0 }) - bottom;
        double height = model.Ground239(H36Footprint, s with { Extra = null }) - bottom;
        double neutralRider = model.Ground239(H36Footprint, s with { Rider = s.Rider with { Y = 0 } }) - bottom;
        string[] labels = ["engine", "rear frame", "upper frame", "right peg", "left peg", "front fork", "handlebar"];
        return new(s.Time, rejection.Station, labels[part], rejection.Before.Ground, bottom, minimum,
            rejection.SweptGround, model.SweptGround239(step, rejection.Before.Ground, rejection.After.Ground), rejection.GroundTransport, s.Roll, s.RollRate, s.Pitch, ext.PitchRate, ext.Height,
            ext.VerticalSpeed, s.YawRate, s.Rider, s.RiderRate, model.Angular239(s), f.Rotation?.FrontGap ?? 0,
            f.Rotation?.RearGap ?? 0, f.Rotation?.BootGap ?? 0, ext.FootExtension, f.Details238?.BootForce ?? default,
            f.Details238?.BootArm ?? default, a.Active.Bike.Drive, s.Steer, f.FrontN, f.RearN,
            f.Rotation?.BootNormal ?? 0, f.Rotation?.RollAcceleration ?? 0, f.Rotation?.YawAcceleration ?? 0,
            flat, height, neutralRider);
    }

    private static void Audit239(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        foreach (var variant in Plants239.Take(2))
        {
            var model = Plant238(lab, g, variant);
            var tighter = Plant238(lab, g, variant with { GroundSweep239 = true });
            var dataset = new List<object>();
            int countGround = 0;
            foreach (var id in new[] { "established-powered-slide", "slide-initiation", "held-curve", "held-boot-load" })
            {
                var old = Read199<JsonElement>(Source46(lab, 238, $"sliding/{variant.Id}/{id}.json.gz"));
                var rows = old.GetProperty("Trials").Deserialize<SlideRow238[]>(Json)!;
                var byId = rows.ToDictionary(x => x.Plan.Id);
                var input = Case238(lab, id);
                var start = Start238(input);
                var initial = model.Map(g, start.Seed.State, input.Last);
                double until = initial.Time + 2;
                var inspected = rows.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(oldRow =>
                {
                    var plan = oldRow.Plan;
                    var tape = ArchivedCommands239(start, input, until, plan, byId);
                    GroundFailure239? failure = null;
                    var run = RunReduced236(lab, model, initial, start.Seed.Distance, tape, .01, until, null,
                        rejected: r => failure = Failure239(model, r));
                    if (run.Digest != oldRow.Digest || run.Stop != oldRow.Stop)
                        throw new InvalidDataException($"Frozen {variant.Id}/{id}/{plan.Id} differs.");
                    GroundFailure239? tighterFailure = null;
                    var corrected = RunReduced236(lab, tighter, initial, start.Seed.Distance, tape, .01, until, null,
                        rejected: r => tighterFailure = Failure239(tighter, r));
                    return new { plan, run.Stop, run.Digest, run.Station, oldRow.Accepted, Failure = failure,
                        Corrected = new { corrected.Stop, corrected.Digest, corrected.Station,
                            Seconds = corrected.End.Time - initial.Time, Failure = tighterFailure } };
                }).ToArray();
                countGround += inspected.Count(x => x.Stop == "R swept hard-part ground");
                dataset.Add(new { Id = id, Rows = inspected });
            }
            Save(Path.Combine(output, $"audit-{variant.Id}.json.gz"), new { Variant = variant, GroundStops = countGround, Dataset = dataset }, true);
            Console.WriteLine($"{variant.Id}: {countGround} swept-ground refusals");
        }
    }
}
