using System.Text.Json.Serialization;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private const string Base48 = "c609a0557967ac7ef1ed18fd6acba2e84f0d83b0";
    private sealed record Wrapped47(Witness47 Witness);
    private sealed record ExitPair48(Witness47 Diagnostic, Witness47 Recoverable);
    private sealed record AutonomyReference48([property: JsonPropertyName("proposal")] Proposal47 Proposal,
        Checkpoint38 Seed, ClockPlan46 Clock,
        RunDigest46 Live, Activation215[] Tape, Stamp46[] Schedule, double? ControllerStop);
    private sealed record Tape48(string Name, Checkpoint38 Seed, ClockPlan46 Clock, Activation215[] Tape,
        RunDigest46 Expected, Stamp46[] Schedule, double? RefusalTime, Trial47? Trial = null);
    private sealed record ReferenceSet48(double NominalFour, double Recovery30, double Recovery40, object[] Runs);

    private static void TurnIn228(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        var geometry = lab.Geometry(true);
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        switch (arguments.FirstOrDefault())
        {
            case "references": References48(lab, geometry, basis, output); break;
            case "forces": MeasureForces48(lab, geometry, output); break;
            case "runtime": Runtime48(lab, geometry, basis, output); break;
            case "turn-in": Search48(lab, geometry, basis, output, "turn-in"); break;
            case "whole": Search48(lab, geometry, basis, output, "whole"); break;
            case "linked": Linked48(lab, geometry, basis, output); break;
            case "recovery": Recovery48(lab, geometry, basis, output); break;
            case "periodic": Periodic48(lab, geometry, basis, output); break;
            case "trial": TrialReplay48(lab, geometry, output, arguments.Skip(1).ToArray()); break;
            case "transfer": Transfer48(lab, geometry, basis, output); break;
            default: throw new ArgumentException("Use references, forces, runtime, turn-in, whole, linked, recovery, periodic, trial or transfer.");
        }
    }

    private static AutonomyReference48 Autonomous48(Lab38 lab, string name = "autonomous-refine-10") =>
        Read199<AutonomyReference48>(Source46(lab, 227, name + ".json.gz"));

    private static Tape48 AsTape48(string name, Witness47 w) => new(name, w.Seed, w.Clock, w.Tape, w.Digest,
        w.Schedule, w.Digest.Stop.StartsWith("adaptive candidate exhaustion", StringComparison.Ordinal) ?
            w.Digest.End.State.Time : null, w.Trial);

    private static Tape48 AsTape48(string name, AutonomyReference48 r) =>
        new(name, r.Seed, r.Clock, r.Tape, r.Live, r.Schedule, r.ControllerStop);

    private static ExitPair48 FastExit48(Lab38 lab) => Read199<ExitPair48>(Source46(lab, 227, "exit-90-matched.json.gz"));

    private static Witness47 Hub48(Lab38 lab, string name) =>
        Read199<Witness47>(Source46(lab, 227, "witness-" + name + ".json.gz"));

    private static Witness47 Onset48(Lab38 lab, int at) =>
        Read199<Wrapped47>(Source46(lab, 227, $"apex-onset-{at}.json.gz")).Witness;

    private static CanonicalRun46 Replay48(Lab38 lab, Geometry215 g, Tape48 trace, bool enforce = true,
        bool schedule = false)
    {
        var source = new ReferenceTape46(trace.Name, trace.Seed, trace.Tape, trace.Clock.RawEnd!.Value,
            trace.Clock.FinishMeters, "#227 mechanical reference");
        var run = ReplayCanonical46(lab, g, source, trace.Clock, schedule ? trace.Schedule : null,
            controllerStop: trace.RefusalTime);
        if (enforce && !SameMotion46(trace.Expected, Digest46(lab, g, trace.Clock, run)))
            throw new InvalidOperationException($"Reference {trace.Name} differs from its stored mechanical digest.");
        return run;
    }

    private static Start47 AtReview48(CanonicalRun46 run, ClockPlan46 clock, int index)
    {
        var f = run.Motion.Flight;
        var row = f.Steps[index];
        double anchor = clock.Review!.Anchor!.Value;
        double review = Review47(anchor, row.After.Time);
        if (Math.Abs(review - row.After.Time) > ReviewTolerance46) throw new InvalidOperationException("Checkpoint is not a review.");
        var queue = run.Motion.Tape.Where(x => x.Requested < review - ReviewTolerance46).ToArray();
        if (queue.Length < row.After.Next) throw new InvalidOperationException("Missing active commands at checkpoint.");
        return new(new(row.After, f.Distances[index]), queue, clock, row.Forces, anchor);
    }

    private static IEnumerable<int> Reviews48(CanonicalRun46 run, ClockPlan46 clock)
    {
        double anchor = clock.Review!.Anchor!.Value;
        return run.Motion.Flight.Steps.Select((r, i) => (r, i)).Where(x =>
            Math.Abs(Review47(anchor, x.r.After.Time) - x.r.After.Time) <= ReviewTolerance46).Select(x => x.i);
    }

    private static void References48(Lab38 lab, Geometry215 g, Plan45 basis, string output)
    {
        var nominal = Autonomous48(lab);
        var pair = FastExit48(lab);
        Tape48[] tapes = [AsTape48("autonomous-refine-10", nominal), AsTape48("C-07", Hub48(lab, "C-07")),
            AsTape48("E-13", Hub48(lab, "E-13")), AsTape48("reserve-115-07", Hub48(lab, "reserve-115-07")),
            AsTape48("apex-onset-40", Onset48(lab, 40)), AsTape48("apex-onset-30", Onset48(lab, 30)),
            AsTape48("apex-onset-0", Onset48(lab, 0)), AsTape48("fast-straight", pair.Diagnostic),
            AsTape48("fast-preparation", pair.Recoverable), AsTape48("autonomous-reserve", Autonomous48(lab, "autonomous-reserve-115-07"))];
        var runs = tapes.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(trace =>
        {
            var run = Replay48(lab, g, trace, schedule: true);
            var receipt = new { trace.Name, trace.Trial, trace.Expected, RecordedSteps = trace.Schedule.Length,
                Replayed = Digest46(lab, g, trace.Clock, run), Exact = true, Rejected = DescribeRejection45(g, run.Rejected),
                Balance = Balance46(run.Motion.Flight, g) };
            Save(Path.Combine(output, trace.Name + "-reference.json.gz"), new
            { Receipt = receipt, Profile = ProfileLine47(lab, g, run, 12) }, true);
            Console.WriteLine($"Reference {trace.Name} reproduced at {trace.Expected.End.Distance:F3} m");
            return (object)receipt;
        }).ToList();

        double exit = SecondExit44(lab) + 22;
        var start = RollingStart47(lab, g, exit);
        var opening = ReadPlain214<Screen47>(Source46(lab, 227, "opening-trials.json")).Results.Single(x => x.Proposal.Id == "opening-17");
        var openingRun = RunLine47(lab, g, basis, start, opening.Proposal, exit);
        var openingDigest = Digest46(lab, g, start.Clock, openingRun);
        if (openingDigest.End.Distance != opening.End || openingDigest.Steps != opening.Steps)
            throw new InvalidOperationException("Opening-17 no longer agrees with the original screen.");
        var input = new Tape48("opening-17", start.Seed, start.Clock, openingRun.Motion.Tape, openingDigest,
            openingRun.Schedule, ControllerStop46(openingRun), opening);
        var openingProof = Replay48(lab, g, input, schedule: true);
        Save(Path.Combine(output, "opening-17-reference.json.gz"), new { Input = input,
            Profile = ProfileLine47(lab, g, openingProof, 8), openingRun.Decisions, Exact = true }, true);
        runs.Add(new { input.Name, input.Trial, input.Expected, Exact = true });
        Save(Path.Combine(output, "references.json"), new ReferenceSet48(71.56875,
            tapes[5].Trial!.CompleteSeconds!.Value, tapes[4].Trial!.CompleteSeconds!.Value, runs.ToArray()));
    }

    private static void Runtime48(Lab38 lab, Geometry215 g, Plan45 basis, string output)
    {
        var nominal = Autonomous48(lab);
        var start = new Start47(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
        var run = RunLine47(lab, g, basis, start, nominal.Proposal, nominal.Clock.FinishMeters!.Value);
        var digest = Digest46(lab, g, nominal.Clock, run);
        bool match = SameMotion46(digest, nominal.Live);
        Save(Path.Combine(output, "runtime.json"), new { Base = Base48, Policy = nominal.Proposal.Id,
            WorkerCount = 1, UncontendedStudy = true, PhysicalReactionSeconds = ReactionSeconds216, Exact = match,
            Complete = run.Motion.Flight.Final.Distance >= Four45, Timing = Timing44(run.Decisions),
            run.ControllerCpu, run.IntegrationCpu, Digest = digest });
        if (!match) throw new InvalidOperationException("Single-worker baseline differs from #227.");
    }

    private static void TrialReplay48(Lab38 lab, Geometry215 g, string output, string[] paths)
    {
        foreach (string path in paths)
        {
            var archive = Read199<TrialArchive48>(path);
            var run = Replay48(lab, g, archive.Tape, schedule: true);
            Save(Path.Combine(output, archive.Trial.Plan.Id + "-exact-process.json.gz"), new
            {
                archive.Trial, archive.Tape, Replay = Digest46(lab, g, archive.Tape.Clock, run), Exact = true,
                Profile = ProfileLine47(lab, g, run), archive.Rejected
            }, true);
        }
    }
}
