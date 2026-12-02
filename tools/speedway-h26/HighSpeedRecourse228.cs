using System.Text.Json.Serialization;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record ExitSource48([property: JsonPropertyName("top")] Trial47 Top,
        Witness47 Diagnostic, Witness47 Recoverable);

    private static void Linked48(Lab38 lab, Geometry215 g, Plan45 basis, string output)
    {
        var envelope = ReadPlain214<Envelope48>(Path.Combine(output, "force-envelope.json"));
        var pair = Read199<ExitSource48>(Source46(lab, 227, "exit-90-matched.json.gz"));
        var evidence = Read199<Evidence39>(ArchivePath47(lab));
        var reference = ArchiveClock47(lab);
        var h = Horizon47(lab);
        var reached = HistoricalStart47(lab, g, evidence, reference, pair.Top.Start - 1e-8);
        var archived = AsTape48("fast-preparation", pair.Recoverable);
        var prefixSource = new ReferenceTape46("full continuous fast approach", reached.Seed, archived.Tape,
            archived.Clock.RawEnd!.Value, h.Finish, "#227 matched 88.32 km/h exit approach");
        var fullClock = archived.Clock with { FinishMeters = h.Finish };
        var source = ReplayCanonical46(lab, g, prefixSource, fullClock, controllerStop: archived.RefusalTime);
        ValidateJoin(archived.Seed);
        ValidateJoin(archived.Expected.End);
        var reviews = Reviews48(source, fullClock).ToArray();
        var firstReview = reviews.First(i => source.Motion.Flight.Distances[i] >= h.Start);
        var root = AtReview48(source, fullClock, firstReview);
        var w = Window48At(lab, root, Frame.LapMeters);
        var limits = PrefixMinima48(lab, g, source.Motion.Flight, firstReview);
        var guide = Onset48(lab, 40).Trial.Proposal;
        string directory = Path.Combine(output, "linked-tapes");
        Directory.CreateDirectory(directory);
        var cases = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(i =>
        {
            double q(int b) => Radical47(i + 11, b);
            // All prefixes start before the first bend. Branch on a reached review of the same approach.
            double at = h.Exit + new[] { 1d, 6, 12, 19, 25, 30, 36, 41, 47, 53 }[i % 10];
            int cut = reviews.MinBy(j => Math.Abs(source.Motion.Flight.Distances[j] - at));
            var start = AtReview48(source, fullClock, cut);
            double reachedSpeed = Speed38(start.Seed.State, g);
            string id = $"linked-{i:00}";
            var plan = Candidate48(id, guide, i + 133, 100 + i / 12 * 5, 85);
            if (i % 5 == 0)
            {
                double requested = Math.Max(98, reachedSpeed);
                var legacy = guide with { Line = i % 2 == 0 ? null : guide.Line,
                    Drive = guide.Drive! with { PeakKph = requested, NextEntryKph = 71 + 12 * q(3),
                        Coast = .65 + 2.45 * q(7), Preparation = 1 + 11 * q(5) } };
                plan = plan with { Mode = Guidance48.Legacy, Guide = legacy };
            }
            string path = Path.Combine(directory, id + ".json.gz");
            if (File.Exists(path)) return Read199<TrialArchive48>(path).Trial;
            var suffix = Run48(lab, g, basis, start, plan, envelope, w.Finish);
            var combined = Join48(source, suffix, root.Seed, firstReview + 1, cut + 1, limits[cut - firstReview]);
            var seed = new SearchSeed48($"same continuous apex, release at {start.Seed.Distance:F2} m", reachedSpeed, root, w);
            var entry = Capture48(lab, g, seed, plan, combined);
            Save(path, entry, true);
            Console.WriteLine($"{id}: {entry.Trial.Metrics.End:F2} m, peak {entry.Trial.Metrics.PeakKph:F2}, {entry.Trial.Metrics.Stop}");
            return entry.Trial;
        }).ToArray();
        CompleteRecourse48(lab, g, output, "linked", directory, cases);

        void ValidateJoin(Checkpoint38 state)
        {
            var flight = source.Motion.Flight;
            int i = Array.FindIndex(flight.Steps, step => step.After.Time == state.State.Time);
            if (i < 0 || flight.Steps[i].After != state.State || flight.Distances[i] != state.Distance)
                throw new InvalidOperationException("The earlier root does not reproduce the archived fast approach.");
        }
    }

    private static void CompleteRecourse48(Lab38 lab, Geometry215 g, string output, string stage, string directory,
        ScreenEntry48[] cases)
    {
        Save(Path.Combine(output, stage + ".json"), new Stage48(stage, cases));
        var fastest = cases.Where(x => x.Metrics.Completed).OrderBy(x => x.Metrics.Seconds).FirstOrDefault();
        var highest = cases.Where(x => x.Metrics.Completed).OrderByDescending(x => x.Metrics.PeakKph).FirstOrDefault();
        var diagnostic = cases.Where(x => !x.Metrics.Completed).MaxBy(x => x.Metrics.PeakKph);
        var promoted = new[] { fastest, highest, diagnostic }.OfType<ScreenEntry48>().Distinct().Select(trial =>
        {
            var original = Read199<TrialArchive48>(Path.Combine(directory, trial.Plan.Id + ".json.gz"));
            var run = Replay48(lab, g, original.Tape, schedule: true);
            Save(Path.Combine(output, trial.Plan.Id + "-replay.json.gz"), new { Exact = true, original.Trial,
                original.Tape, Profile = ProfileLine47(lab, g, run), Balance = Balance46(run.Motion.Flight, g), original.Rejected,
                AcceptedStates = run.Motion.Flight.Steps.Select((r, i) => new { r.After, Station = run.Motion.Flight.Distances[i] }) }, true);
            return new { trial.Plan.Id, trial.Source, trial.Metrics.Completed, trial.Metrics.PeakKph, trial.Metrics.Seconds };
        }).ToArray();
        Save(Path.Combine(output, stage + "-promoted.json"), promoted);
    }

    private static (double Boundary, double Ground)[] PrefixMinima48(Lab38 lab, Geometry215 g, Flight38 f, int start)
    {
        var shape = H36Footprint;
        var state = f.Steps[start].After;
        double edge = shape.Clearance(lab.Track, g, state, true), floor = shape.GroundMargin(g, state);
        double boundary = edge, ground = floor;
        var reserves = new (double Boundary, double Ground)[f.Steps.Length - start];
        reserves[0] = (boundary, ground);
        for (int i = start + 1; i < f.Steps.Length; i++)
        {
            var step = f.Steps[i];
            double next = shape.Clearance(lab.Track, g, step.After, true), hard = shape.GroundMargin(g, step.After);
            boundary = Math.Min(boundary, Math.Min(edge, next) - shape.TransportBound(g, step) * .5);
            ground = Math.Min(ground, Math.Min(floor, hard) - shape.TransportBound(g, step, groundOnly: true) * .5);
            reserves[i - start] = (boundary, ground);
            edge = next;
            floor = hard;
        }
        return reserves;
    }

    private static CanonicalRun46 Join48(CanonicalRun46 source, CanonicalRun46 suffix, Checkpoint38 root, int first,
        int count, (double Boundary, double Ground) prefixMinima)
    {
        var prefix = source.Motion.Flight;
        var tail = suffix.Motion.Flight;
        if (suffix.Motion.Seed.State != prefix.Steps[count - 1].After ||
            suffix.Motion.Seed.Distance != prefix.Distances[count - 1])
            throw new InvalidOperationException("High-speed branch does not match the continuous prefix.");
        var f = tail with { Steps = [.. prefix.Steps[first..count], .. tail.Steps],
            Distances = [.. prefix.Distances[first..count], .. tail.Distances],
            Ground = Math.Min(prefixMinima.Ground, tail.Ground), Boundary = Math.Min(prefixMinima.Boundary, tail.Boundary) };
        return suffix with { Motion = suffix.Motion with { Seed = root, Flight = f },
            Schedule = [.. source.Schedule[first..count], .. suffix.Schedule] };
    }
}
