namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Periodic48(Lab38 lab, Geometry215 g, Plan45 basis, string output)
    {
        var nominal = Autonomous48(lab);
        var recovered = ReadPlain214<Stage48>(Path.Combine(output, "recovery.json"));
        var final = recovered.Results.Where(x => x.Metrics.Completed && x.Metrics.PeakKph >= 100)
            .OrderBy(x => x.Metrics.Seconds).First();
        var phase = Read199<TrialArchive48>(Path.Combine(output, "turn-in-tapes", "turn-120-08.json.gz")).Trial;
        var prior = Read199<ExitSource48>(Source46(lab, 227, "exit-90-matched.json.gz")).Top.Proposal;
        var calibration = ReadPlain214<Envelope48>(Path.Combine(output, "force-envelope.json"));
        double bend = lab.Bend.Length;
        double accelerationEnd = phase.Seed.Distance - Frame.LapMeters;
        int ordinal = int.Parse(final.Plan.Id.AsSpan("recovery-".Length), System.Globalization.CultureInfo.InvariantCulture);
        double recoveryStart = Half44 + new[] { 29d, 40, 52, 66, 81 }[ordinal % 5];
        var opening = phase.Plan with { Guide = nominal.Proposal, Id = "periodic-high-speed", Mode = Guidance48.Legacy };
        var approach = phase.Plan with { Guide = prior, Mode = Guidance48.Legacy };
        var acceleration = approach with { Guide = prior with
            { Drive = prior.Drive! with { Onset = 0, Diagnostic = true } } };
        var start = new Start47(nominal.Seed, [], nominal.Clock, null, nominal.Clock.Review!.Anchor!.Value);
        var candidates = new[] { 0d, 8d }.AsParallel().AsOrdered().WithDegreeOfParallelism(2).Select(earlier =>
        {
            bool engaged = false;
            var phases = new List<object>();
            string key = earlier == 0 ? "periodic-original-switch" : "periodic-earlier-preparation";
            var run = Run48(lab, g, basis, start, opening with { Id = key }, calibration, Four45, periodic: Select);
            var digest = Digest46(lab, g, nominal.Clock, run);
            var tape = new Tape48(key, start.Seed, nominal.Clock, run.Motion.Tape, digest, run.Schedule, ControllerStop46(run));
            var replay = Replay48(lab, g, tape, schedule: true);
            var f = run.Motion.Flight;
            bool complete = f.Final.Distance >= Four45;
            bool exact = SameMotion46(digest, Digest46(lab, g, nominal.Clock, replay));
            double? elapsed = complete ? AtPhase43(lab, g, run.Motion, 4 * Frame.LapMeters).Time -
                AtPhase43(lab, g, run.Motion, 0).Time : null;
            Save(Path.Combine(output, key + ".json.gz"), new { Name = key, ArchivedCommands = 0, Opening = opening,
                Approach = approach, Acceleration = acceleration, Turn = phase.Plan, Recovery = final.Plan,
                Tape = tape, Exact = exact, Profile = ProfileLine47(lab, g, run), Activity = phases,
                run.Decisions, Rejected = DescribeRejection45(g, run.Rejected) }, true);
            return new { Name = key, Complete = complete, Exact = exact, Elapsed = elapsed, Digest = digest,
                ArchivedCommands = 0, run.ControllerCpu, run.IntegrationCpu, Timing = Timing44(run.Decisions) };

            Plan48 Select(Checkpoint38 at, Forces215? loads)
            {
                double station = at.Distance;
                double period = station - Frame.LapMeters * Math.Floor(station / Frame.LapMeters);
                var body = lab.Course.Mark(at.State, g);
                double error = Math.Abs(Difference38(Heading38(at.State), body.Road.Heading));
                if (!engaged && station > nominal.Proposal.Opening!.Handoff + 16 && period < bend - 25 &&
                    (loads?.Front.Normal ?? 0) > 250 && error < .12) engaged = true;
                Plan48 next = !engaged ? opening : period < bend ? approach :
                    period < accelerationEnd - earlier && (loads?.Front.Normal ?? 0) > 190 && error < .14
                        ? acceleration : period < recoveryStart ? phase.Plan : final.Plan;
                phases.Add(new { station, Period = period, Phase = next.Id, Front = loads?.Front.Normal, HeadingError = error });
                return next;
            }
        }).ToArray();
        Save(Path.Combine(output, "periodic.json"), new { SelectedLocal = final.Plan.Id, NativeWorlds = 0, Cases = candidates });
    }
}
