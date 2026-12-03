namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Speed232Result(string Model, int SourceBandKph, double SourceSpeedKph, double ForkSpeedKph,
        double ForkStation, Plan48 Plan, Metrics48 Metrics, RunDigest46 Digest, bool Exact);

    private static void Speed232(Lab38 lab, string output)
    {
        var stock = lab.Geometry(true);
        var boost = AsTape48("reached acceleration", FastExit48(lab).Diagnostic);
        var coast = Original229(lab, "turn-in", "turn-120-08").Trial.Plan;
        var recovery = Original229(lab, "recovery", "recovery-21");
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var results = new List<Speed232Result>();
        foreach (var model in GamePhysics232.Main)
        {
            var g = Plant232(lab, model);
            var calibration = Calibration232(output, model.Name);
            var source = new Start47(boost.Seed, [], boost.Clock, null, boost.Clock.Review!.Anchor!.Value);
            var root = Match232(source, stock, g).Seed;
            var trace = new ReferenceTape46(boost.Name, root, boost.Tape, boost.Clock.RawEnd!.Value, boost.Clock.FinishMeters, "reached acceleration");
            var run = ReplayCanonical46(lab, g, trace, boost.Clock, controllerStop: boost.RefusalTime);
            var f = run.Motion.Flight;
            var window = recovery.Trial.Window with { Start = root.Distance };
            var eligible = Reviews48(run, boost.Clock).Where(i => f.Distances[i] < window.Entry).ToArray();
            if (eligible.Length == 0) throw new InvalidOperationException("No approach was physically reached.");
            var reserve = PrefixMinima48(lab, g, f, 0);
            var directory = Path.Combine(output, "speed", model.Name);
            Directory.CreateDirectory(directory);
            var receipt = new[] { 100, 110, 120 }.SelectMany(band => Enumerable.Range(0, 6).Select(i => (band, i)))
                .AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
                {
                    var (band, i) = job;
                    string id = $"{model.Name}-{band}-{i}";
                    string path = Path.Combine(directory, id + ".json.gz");
                    if (File.Exists(path)) return Read199<Speed232Result>(path);
                    int reached = eligible.MinBy(n => Math.Abs(band - Speed38(f.Steps[n].After, g)));
                    double rewind = new[] { 0d, 6, 12, 18, 25, 32 }[i];
                    int fork = eligible.MinBy(n => Math.Abs(f.Distances[n] - (f.Distances[reached] - rewind)));
                    var at = AtReview48(run, boost.Clock, fork);
                    var clock = End229(boost.Clock, root.State.Time + 18, window.Finish);
                    var policy = i is 2 or 4 ? coast with { Id = id, PeakDemand = band } :
                        Candidate48(id, coast.Guide, 180 + i + band, band, 85 + (i % 3));
                    var suffix = Run48(lab, g, basis, at with { Clock = clock }, policy, calibration, window.Finish,
                        periodic: (state, _) => state.Distance >= window.Entry + 36 && i < 5
                            ? recovery.Trial.Plan : policy);
                    var combined = Join48(run, suffix, root, 0, fork + 1,
                        (Math.Min(f.Boundary, reserve[fork].Boundary), Math.Min(f.Ground, reserve[fork].Ground)));
                    var tape = Capture229(lab, g, id, clock, combined);
                    var replay = Replay48(lab, g, tape, enforce: false);
                    var exact = SameMotion46(tape.Expected, Digest46(lab, g, clock, replay));
                    if (!exact) throw new InvalidOperationException("High-speed branch did not replay by commands.");
                    // Report accepted minima from the independent replay, excluding later rejected source motion.
                    var metrics = Observe48(g, replay, window) with { Stop = combined.Motion.Flight.Stop };
                    var score = new Speed232Result(model.Name, band, Speed38(f.Steps[reached].After, g),
                        Speed38(at.Seed.State, g), at.Seed.Distance, policy, metrics, tape.Expected, exact);
                    Save(Path.Combine(directory, id + "-commands.json.gz"), new { Tape = tape, score.Exact,
                        Profile = ProfileLine47(lab, g, replay, 6), suffix.Decisions,
                        Rejected = DescribeRejection45(g, suffix.Rejected) }, true);
                    Save(path, score, true);
                    Console.WriteLine($"{id}: {score.Metrics.PeakKph:F2} km/h at peak, end {score.Metrics.End:F2} m, {score.Metrics.Stop}");
                    return score;
                }).ToArray();
            Save(Path.Combine(output, $"speed-{model.Name}.json"), receipt);
            results.AddRange(receipt);
        }
        Save(Path.Combine(output, "speed.json"), results.ToArray());
    }
}
