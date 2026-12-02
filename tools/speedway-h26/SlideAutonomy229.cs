using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Guard229(string Name, double DriveEnd, double FrontMin, double RollRateMax, double Lookahead);
    private sealed record Freeze229(Guard229? Policy, Proposal47 Fallback, Held48[] Starts);
    private sealed record AutonomousReceipt229(string Name, bool Complete, double? FlyingSeconds, RunDigest46 Digest,
        LapReceipt44[] Laps, double ControllerCpu, double IntegrationCpu, object Timing, double PeakKph);

    private static void Autonomous229(Lab38 lab, Geometry215 g, string output, string[] arguments)
    {
        var nominal = Autonomous48(lab);
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var start = new Start47(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
        var envelope = ReadPlain214<Envelope48>(Source46(lab, 228, "force-envelope.json"));
        var turn = Original229(lab, "turn-in", "turn-120-08").Trial.Plan;
        var rear = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var opening = turn with { Guide = nominal.Proposal, Id = "opening", Mode = Guidance48.Legacy };
        var freezePath = Path.Combine(output, "freeze.json");
        if (arguments.Contains("nominal"))
        {
            Guard229[] policies = [new("guard-early", 13, 420, .68, 34), new("guard-longer", 23, 475, .48, 41)];
            var nominalRuns = policies.AsParallel().AsOrdered().WithDegreeOfParallelism(2).Select(policy =>
                (Policy: policy, Result: Ride(policy.Name, start, policy))).ToArray();
            Save(Path.Combine(output, "nominal.json"), nominalRuns.Select(x => new { x.Policy, x.Result }).ToArray());
            var selected = nominalRuns.Where(x => x.Result.Complete && x.Result.FlyingSeconds < 71.56875)
                .OrderBy(x => x.Result.FlyingSeconds).FirstOrDefault();
            Held48[] fresh = [new("fresh-229-A", -.09, .052), new("fresh-229-B", .11, -.044),
                new("fresh-229-C", -.19, -.060), new("fresh-229-D", .20, .061)];
            Save(freezePath, new Freeze229(selected.Policy, nominal.Proposal, fresh));
        }
        else if (arguments.Contains("held"))
        {
            var freeze = ReadPlain214<Freeze229>(freezePath);
            var held = freeze.Starts.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(h =>
            {
                var eq = SteadyCircle215(lab.Engine(g), g, lab.Fixture.Rest(g, NominalSupport216),
                    (40 + h.DeltaKph) / 3.6, 0, nominal.Seed.State.Time, lab.Fixture.Ratio, balanceRider: true);
                if (eq.Residual > .005) throw new InvalidOperationException("Fresh equilibrium failed.");
                var seed = new Checkpoint38(Place36(eq.State, lab.Bend.Entry + nominal.Seed.Distance, 8.2 + h.Offset), nominal.Seed.Distance);
                return Ride(h.Name, start with { Seed = seed }, freeze.Policy, freeze.Fallback);
            }).ToArray();
            Save(Path.Combine(output, "held.json"), held);
        }
        else if (arguments.Contains("divergence"))
        {
            var reference = AsTape48("transferred-reserve", Autonomous48(lab, "autonomous-reserve-115-07"));
            var local = AsTape48("local-reserve", Hub48(lab, "reserve-115-07"));
            var recovery = Original229(lab, "turn-in", "turn-120-08").Tape;
            var sources = new[] { reference, local, recovery }.Concat(new[] { "periodic-original-switch", "periodic-earlier-preparation" }
                .Select(id => Read199<System.Text.Json.JsonElement>(Source46(lab, 228, id + ".json.gz"))
                    .GetProperty("Tape").Deserialize<Tape48>(Json)!));
            var runs = sources.AsParallel().AsOrdered().WithDegreeOfParallelism(3).Select(t =>
            {
                var replay = Replay48(lab, g, t, schedule: true);
                return new { t.Name, Profile = ProfileLine47(lab, g, replay, 8), t.Expected.Stop };
            }).ToArray();
            Save(Path.Combine(output, "divergence.json.gz"), runs, true);
        }
        else throw new ArgumentException("Use autonomy nominal, held or divergence.");

        AutonomousReceipt229 Ride(string id, Start47 root, Guard229? policy, Proposal47? fallback = null)
        {
            var activity = new List<object>();
            var run = policy is null ? RunLine47(lab, g, basis, root, fallback ?? nominal.Proposal, Four45) :
                Run48(lab, g, basis, root, opening, envelope, Four45, periodic: Select, intervention: Stabilize);
            var f = run.Motion.Flight;
            bool complete = f.Final.Distance >= Four45;
            double? seconds = complete ? AtPhase43(lab, g, run.Motion, 4 * Frame.LapMeters).Time -
                AtPhase43(lab, g, run.Motion, 0).Time : null;
            var laps = Enumerable.Range(0, Math.Clamp((int)Math.Floor(f.Final.Distance / Frame.LapMeters), 0, 4))
                .Select(i => Lap44(lab, g, run.Motion, i)).ToArray();
            var tape = Capture229(lab, g, id, root.Clock, run);
            var result = new AutonomousReceipt229(id, complete, seconds, tape.Expected, laps, run.ControllerCpu,
                run.IntegrationCpu, Timing44(run.Decisions), f.Steps.Length == 0 ? 0 : f.Steps.Max(s => Speed38(s.After, g)));
            Save(Path.Combine(output, id + ".tape.json.gz"), tape, true);
            Save(Path.Combine(output, id + ".run.json.gz"), new { Result = result, ArchivedCommands = root.Queue.Length,
                Activity = activity, Profile = ProfileLine47(lab, g, run, 12), Rejected = DescribeRejection45(g, run.Rejected) }, true);
            Console.WriteLine($"{id}: {f.Final.Distance:F2} m {f.Stop}");
            return result;

            Plan48 Select(Checkpoint38 at, Forces215? loads)
            {
                double phase = at.Distance - Half44 * Math.Floor(at.Distance / Half44);
                double speed = Speed38(at.State, g);
                double rate = RollRate36(at.State, g.Motion(at.State).BodyRate);
                double error = Difference38(Heading38(at.State), lab.Course.Mark(at.State, g).Road.Heading);
                Plan48 selected = opening;
                if (at.Distance >= Frame.LapMeters && loads is not null)
                {
                    if (Half44 - phase < policy!.Lookahead && loads.Front.Normal >= policy.FrontMin &&
                        Math.Abs(rate) <= policy.RollRateMax && Math.Abs(error) <= .075) selected = turn;
                    else if (phase > 36 && phase < 86 && Math.Abs(rate) < .64 && loads.Front.Normal > 485) selected = rear;
                }
                activity.Add(new { at.Distance, Phase = phase, SpeedKph = speed, FrontLoad = loads?.Front.Normal,
                    RollRate = rate, HeadingError = error, Selection = selected.Id });
                return selected;
            }

            RollReference36 Stabilize(ReferenceContext44 c, RollReference36 reference)
            {
                if (c.Station < Frame.LapMeters) return reference;
                double phase = c.Station - Half44 * Math.Floor(c.Station / Half44);
                double beyondExit = phase - lab.Bend.Length;
                double error = Difference38(Heading38(c.State), c.Body.Road.Heading);
                if (beyondExit is >= 0 && beyondExit < policy!.DriveEnd && c.FrontLoad > policy.FrontMin &&
                    Math.Abs(c.RollRate) < policy.RollRateMax && c.Aperture > .095 && Math.Abs(error) < .07)
                    return reference with { Drive = Math.Max(reference.Drive, .72f) };
                if (phase > Half44 - policy!.Lookahead && (Math.Abs(c.RollRate) > policy.RollRateMax || c.FrontLoad < policy.FrontMin))
                    return reference with { Roll = Math.Clamp(reference.Roll - .11 * c.RollRate, c.Floor, .43),
                        Drive = Math.Min(reference.Drive, .24f) };
                return reference;
            }
        }
    }
}
