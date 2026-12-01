namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Held48(string Name, double DeltaKph, double Offset);
    private sealed record Freeze48(string Selection, Plan48? Policy, Proposal47 Baseline, Held48[] Starts);
    private sealed record Case48(string Name, bool Four, bool Exact, double? Time, RunDigest46 Digest,
        LapReceipt44[] Laps, double ControllerCpu, double IntegrationCpu, object Timing);

    private static void Transfer48(Lab38 lab, Geometry215 g, Plan45 basis, string output)
    {
        var nominal = Autonomous48(lab);
        var changed = Autonomous48(lab, "autonomous-reserve-115-07");
        var envelope = ReadPlain214<Envelope48>(Path.Combine(output, "force-envelope.json"));
        var whole = ReadPlain214<Stage48>(Path.Combine(output, "whole.json"));
        var chosen = whole.Results.Where(x => x.Metrics.Completed && x.Plan.Mode != Guidance48.Legacy)
            .GroupBy(x => x.Source).Select(group => group.OrderByDescending(x => x.Metrics.PeakKph >= 100)
                .ThenBy(x => x.Metrics.Seconds).First()).OrderBy(x => x.Source, StringComparer.Ordinal).ToArray();
        var old = Replay48(lab, g, AsTape48("refine-10", nominal));
        var fail = Replay48(lab, g, AsTape48("reserve-115-07", changed));
        var local = AsTape48("local-reserve-115-07", Hub48(lab, "reserve-115-07"));
        var localMotion = Replay48(lab, g, local);
        double[] diagnosticStations = [275, 295, 440, 468, 492, 506];
        var sources = new[] { (Name: nominal.Proposal.Id, Clock: nominal.Clock, Run: old),
            (Name: changed.Proposal.Id, Clock: changed.Clock, Run: fail), (Name: local.Name, Clock: local.Clock, Run: localMotion) };
        var crossover = sources.AsParallel().AsOrdered().WithDegreeOfParallelism(3).Select(s =>
        {
            var f = s.Run.Motion.Flight;
            var reviews = Reviews48(s.Run, s.Clock).ToArray();
            var result = diagnosticStations.Where(distance => distance >= s.Run.Motion.Seed.Distance).Select(distance =>
            {
                var at = AtReview48(s.Run, s.Clock, reviews.MinBy(i => Math.Abs(f.Distances[i] - distance)));
                var candidate = new[] { nominal.Proposal, changed.Proposal }.Select(p =>
                {
                    var finish = at.Seed.Distance + 12;
                    var r = RunLine47(lab, g, basis, at, p, finish);
                    var cfg = at.Clock with { FinishMeters = finish };
                    var digest = Digest46(lab, g, cfg, r);
                    return new { p.Id, digest, r.Motion.Tape, r.Schedule, r.Decisions, r.Rejected };
                }).ToArray();
                var body = lab.Course.Mark(at.Seed.State, g);
                var authority = ProjectForce42(g, at.Seed.State, at.Last!);
                return new { Target = distance, at.Seed, at.Queue, at.Clock, Kph = body.Speed * 3.6,
                    HeadingError = Difference38(Heading38(at.Seed.State), body.Road.Heading), body.AngularVelocity,
                    Roll = at.Seed.State.Pose.Roll, RollRate = RollRate36(at.Seed.State, g.Motion(at.Seed.State).BodyRate),
                    Front = at.Last!.Front.Normal, Rear = at.Last.Rear.Normal, at.Last.RearSlip, authority, Cases = candidate };
            }).ToArray();
            return new { s.Name, Cases = result };
        }).ToArray();
        Save(Path.Combine(output, "transfer-matched.json.gz"), crossover, true);

        var baselineRoot = new Start47(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
        var candidates = chosen.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(trial =>
        {
            var policy = trial.Plan with { Guide = trial.Plan.Guide with { Opening = nominal.Proposal.Opening } };
            string key = "nominal-" + policy.Id;
            return (Policy: policy, Result: AutonomousCase48(lab, g, basis, envelope, baselineRoot, policy,
                nominal.Proposal, key, output));
        }).ToArray();
        Save(Path.Combine(output, "nominal-transfer.json"), candidates.Select(x => new { x.Policy, x.Result }).ToArray());

        var best = candidates.Where(x => x.Result.Four && x.Result.Time < 71.56875).OrderBy(x => x.Result.Time).FirstOrDefault();
        Held48[] fresh = [new("held-A", -.13, -.034), new("held-B", .16, .046),
            new("held-C", -.22, .068), new("held-D", .24, -.071)];
        var freeze = new Freeze48(best.Policy is null ? "No faster complete nominal transfer. Freeze unchanged refine-10." :
            "Freeze fastest complete nominal transfer before opening the four held starts.", best.Policy, nominal.Proposal, fresh);
        Save(Path.Combine(output, "freeze.json"), freeze);
        var held = fresh.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(h =>
        {
            var equilibrium = SteadyCircle215(lab.Engine(g), g, lab.Fixture.Rest(g, NominalSupport216),
                (40 + h.DeltaKph) / 3.6, 0, nominal.Seed.State.Time, lab.Fixture.Ratio, balanceRider: true);
            if (equilibrium.Residual > .005) throw new InvalidOperationException("Fresh equilibrium failed.");
            var seed = new Checkpoint38(Place36(equilibrium.State, lab.Bend.Entry + nominal.Seed.Distance, 8.2 + h.Offset), nominal.Seed.Distance);
            return AutonomousCase48(lab, g, basis, envelope, baselineRoot with { Seed = seed }, freeze.Policy, freeze.Baseline, h.Name, output);
        }).ToArray();
        Save(Path.Combine(output, "held.json"), new { Freeze = freeze, Cases = held });
    }

    private static Case48 AutonomousCase48(Lab38 lab, Geometry215 g, Plan45 basis, Envelope48 envelope, Start47 start,
        Plan48? policy, Proposal47 baseline, string name, string output)
    {
        var run = policy is null ? RunLine47(lab, g, basis, start, baseline, Four45) :
            Run48(lab, g, basis, start, policy, envelope, Four45);
        var f = run.Motion.Flight;
        var digest = Digest46(lab, g, start.Clock, run);
        var tape = new Tape48(name, start.Seed, start.Clock, run.Motion.Tape, digest, run.Schedule, ControllerStop46(run));
        var replay = Replay48(lab, g, tape, schedule: true);
        bool same = SameMotion46(digest, Digest46(lab, g, start.Clock, replay));
        bool four = same && f.Final.Distance >= Four45;
        double? time = four ? AtPhase43(lab, g, run.Motion, 4 * Frame.LapMeters).Time - AtPhase43(lab, g, run.Motion, 0).Time : null;
        var laps = Enumerable.Range(0, Math.Clamp((int)Math.Floor(f.Final.Distance / Frame.LapMeters), 0, 4))
            .Select(i => Lap44(lab, g, run.Motion, i)).ToArray();
        var result = new Case48(name, four, same, time, digest, laps, run.ControllerCpu, run.IntegrationCpu, Timing44(run.Decisions));
        Save(Path.Combine(output, name + ".json.gz"), new { Case = result, Tape = tape, ArchivedCommands = 0,
            Profile = ProfileLine47(lab, g, run, 14), run.Decisions, Rejected = DescribeRejection45(g, run.Rejected),
            AcceptedStates = four ? f.Steps.Select((r, i) => new { r.After, Station = f.Distances[i] }) : null }, true);
        Console.WriteLine($"{name}: {f.Final.Distance:F2} m {f.Stop}, exact {same}");
        return result;
    }
}
