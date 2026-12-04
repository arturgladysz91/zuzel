using System.Text.Json;
using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record CauseSample234(double Station, State215 State, Activation215[] Pending, double Kph,
        double VelocityError, double YawError, double RollRate, double EffectiveRollMomentum, double YawRate,
        double Curvature, double Inward, double Along, double FrontNormal, double RearNormal, double FrontContactUse,
        double RearContactUse, double FrontYawBand, double FrontRollBand, double RearSlip, double RearKineticJ,
        double RearFx, double RearFy, double FrontFx, double FrontFy, double Ground, double Boundary,
        double EngineLoss, double SlideLoss, double Energy);

    private static void Causes234(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var witness = Tape234(Source46(lab, 232, "speed/B/B-100-0-commands.json.gz"));
        var control = Replay48(lab, g, witness);
        var baseline = Views(control, witness);
        var band = new[] { 105, 110, 115, 120 };
        var window = Original229(lab, "recovery", "recovery-21").Trial.Window;
        Save(Path.Combine(output, "witness.json.gz"), new { Tape = witness, Profile = baseline,
            Finish = Observe48(g, control, window with { Start = witness.Seed.Distance }) }, true);
        var summary = FailedApproaches234().Select((id, i) => (id, TargetKph: band[i]))
            .AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(job =>
            {
                var recording = Source234(lab, $"recourse/tapes/{job.id}.json.gz");
                var archive = Read199<System.Text.Json.JsonElement>(recording);
                var tape = Tape234(recording);
                var historical = archive.GetProperty("Decisions").Deserialize<StateDecision44[]>(Json)!;
                var plant = Carrier234(lab);
                var run = Replay48(lab, plant, tape);
                var flow = run.Motion.Flight;
                var profile = Views(run, tape);
                var alternatives = new[] { window.Exit, window.Entry - 38, window.Entry - 29, window.Entry - 20,
                    window.Entry - 12, window.Entry - 5, flow.Final.Distance - 3, flow.Final.Distance }
                    .Select(station => profile.MinBy(x => Math.Abs(x.Station - station))!).DistinctBy(x => x.State.Time)
                    .Select(state => Alternatives(plant, Review234(run, tape, state.State.Time))).ToArray();
                var paired = profile.Select(s => new { Test = s, Witness = baseline.MinBy(b => Math.Abs(b.Station - s.Station)) }).ToArray();
                var firstRoll = paired.FirstOrDefault(x => x.Test.Station > window.Exit &&
                    Math.Abs(x.Test.RollRate) > Math.Abs(x.Witness!.RollRate) + .4);
                var firstLoad = profile.FirstOrDefault(x => x.Station > window.Exit && x.FrontNormal < 150);
                var firstSlide = profile.FirstOrDefault(x => x.Station > window.Exit && Math.Abs(x.RearSlip) > .35);
                var maxRoll = profile.MaxBy(x => Math.Abs(x.RollRate))!;
                var result = new { job.id, job.TargetKph, ReplayStop = flow.Stop, RecordedStop = historical.LastOrDefault()?.Refusal,
                    End = flow.Final, FirstRoll = firstRoll?.Test,
                    FirstLoad = firstLoad, FirstHighWheelspin = firstSlide, MaximumRate = maxRoll,
                    First = profile[0], Last = profile[^1], Peak = profile.Max(x => x.Kph),
                    DirectVariants = alternatives.Sum(a => a.Rows.Count(x => x.Direct.Verified)),
                    Disagreements = alternatives.Sum(a => a.Rows.Count(x => x.Forecast.Verified != x.Direct.Verified)) };
                Save(Path.Combine(output, job.id + ".json.gz"), new { Tape = tape, result, Paired = paired, alternatives,
                    Rejection = DescribeRejection45(plant, run.Rejected), HistoricalRejection = archive.GetProperty("Rejected"), Balance = Balance46(flow, plant) }, true);
                Console.WriteLine($"{job.id}: {result.Peak:F2} km/h at review, {flow.Stop}");
                return result;
            }).ToArray();
        Save(Path.Combine(output, "causes.json"), new { Base234, Witness = witness.Name, Window = window, Cases = summary });

        CauseSample234[] Views(CanonicalRun46 run, Tape48 tape)
        {
            var f = run.Motion.Flight;
            return Reviews48(run, tape.Clock).Select(i =>
            {
                var at = AtReview48(run, tape.Clock, i);
                var row = f.Steps[i];
                var s = row.After;
                var force = row.Forces;
                var road = lab.Course.Mark(s, g).Road;
                var m = g.Motion(s);
                double speed = Speed38(s, g);
                double inward = Inward229(g, row);
                return new CauseSample234(at.Seed.Distance, s, at.Queue.Skip(s.Next).ToArray(), speed,
                    Difference38(Heading38(s), road.Heading), Difference38(s.Pose.Yaw, road.Heading),
                    RollRate36(s, m.BodyRate), s.Pose.Body(s.Angular).X,
                    m.WorldRate.Z, inward / Math.Max(1e-8, Math.Pow(speed / 3.6, 2)), inward,
                    (speed - Speed38(row.Before, g)) / (3.6 * row.Plan.Duration), force.Front.Normal, force.Rear.Normal,
                    force.Front.Utilization, force.Rear.Utilization, force.FrontYawBand, force.FrontRollBand, force.RearSlip,
                    s.Wheel * s.Wheel / (2 * g.Base.WheelInertia), force.Rear.Longitudinal, force.Rear.Lateral,
                    force.Front.Longitudinal, force.Front.Lateral, H36Footprint.GroundMargin(g, s),
                    H36Footprint.Clearance(lab.Track, g, s), force.EngineLoss, force.SlideLoss, row.EnergyAfter);
            }).ToArray();
        }

        ProbeSet234 Alternatives(Geometry215 plant, Start47 at)
        {
            const double horizon = .155;
            var model = lab.Engine(plant);
            var active = at.Seed.State.Command;
            var expert = Choose44(lab, plant, model, H36Footprint, at.Seed, at.Last, at.Queue,
                Route234(Basis233(lab), Autonomous48(lab).Proposal, at.Seed.Distance), Basis233(lab));
            var candidates = new List<(string, Command215)> { ("hold", active) };
            if (expert.Command is { } offered) candidates.Add(("legacy", offered));
            foreach (var (name, turn, drive, forward) in new[] { ("countersteer-coast", -.038, 0f, .05),
                ("recover-coast", .038, 0f, .05), ("progressive", -.016, .25f, .07),
                ("partial-load", -.025, .48f, .08), ("high-drive", .008, .75f, .06) })
                candidates.Add((name, active with { Bike = new((float)Math.Clamp(active.Bike.SteeringRadians + turn, -.37, .37), drive),
                    Target = active.Target with { X = Math.Clamp(active.Target.X + forward, -.22, .22) } }));
            var rows = candidates.Select(c =>
            {
                var clock = End229(at.Clock, at.Seed.State.Time + horizon);
                var queue = Submit38(at.Seed, at.Queue, c.Item2);
                var modelRun = ReplayCanonical46(lab, plant, new ReferenceTape46(c.Item1, at.Seed, queue,
                    clock.RawEnd!.Value, null, "direct unchanged canonical integration"), clock);
                var actual = modelRun.Motion.Flight;
                return new Alternative234(c.Item1, c.Item2, Verify234(lab, plant, model, at.Seed, at.Queue, c.Item2, horizon),
                    CertificateFrom234(plant, actual with { Stop = actual.Final.State.Time >= at.Seed.State.Time + horizon - 1e-9
                        ? "verified interval" : actual.Stop }, at.Seed.State));
            }).ToArray();
            return new(at.Seed, at.Queue.Skip(at.Seed.State.Next).ToArray(), expert.Note, rows);
        }
    }

    private sealed record ProbeSet234(Checkpoint38 Start, Activation215[] Pending, StateDecision44 Legacy, Alternative234[] Rows);
    private sealed record Alternative234(string Name, Command215 Command, Certificate234 Forecast, Certificate234 Direct);
}
