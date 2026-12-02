namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Recovery48(Lab38 lab, Geometry215 g, Plan45 basis, string output)
    {
        var known = Read199<TrialArchive48>(Path.Combine(output, "turn-in-tapes", "turn-120-08.json.gz"));
        var earlier = Read199<ExitSource48>(Source46(lab, 227, "exit-90-matched.json.gz")).Top;
        var reached = HistoricalStart47(lab, g, Read199<Evidence39>(ArchivePath47(lab)), ArchiveClock47(lab), earlier.Start - 1e-8);
        var r = known.Tape;
        var h = Horizon47(lab);
        var clock = r.Clock with { FinishMeters = h.Finish };
        var input = new ReferenceTape46("100.99 km/h slide", reached.Seed, r.Tape, clock.RawEnd!.Value, h.Finish,
            "observed continuous approach from the archived physical equilibrium");
        var source = ReplayCanonical46(lab, g, input, clock, controllerStop: r.RefusalTime);
        var terminal = source.Motion.Flight.Final;
        if (terminal != r.Expected.End) throw new InvalidOperationException("Cannot trace the achieved slide back to the full root.");
        var rows = source.Motion.Flight;
        var reviews = Reviews48(source, clock).ToArray();
        int first = reviews.First(i => rows.Distances[i] >= h.Start);
        var root = AtReview48(source, clock, first);
        var w = Window48At(lab, root, Frame.LapMeters);
        var limits = PrefixMinima48(lab, g, rows, first);
        var model = ReadPlain214<Envelope48>(Path.Combine(output, "force-envelope.json"));
        var guide = Onset48(lab, 40).Trial.Proposal;
        var lines = guide.Line!;
        string directory = Path.Combine(output, "recovery-tapes");
        Directory.CreateDirectory(directory);
        var receipts = Enumerable.Range(0, 50).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(i =>
        {
            string id = $"recovery-{i:00}";
            string saved = Path.Combine(directory, id + ".json.gz");
            if (File.Exists(saved)) return Read199<TrialArchive48>(saved).Trial;
            double q(int b) => Radical47(i + 1, b);
            double fork = h.Next + new[] { 29d, 40, 52, 66, 81 }[i % 5];
            int cut = reviews.MinBy(j => Math.Abs(rows.Distances[j] - fork));
            var at = AtReview48(source, clock, cut);
            var second = lines.Second with { Exit = 6.0 + 2.45 * q(3), ExitSlope = -.06 + .12 * q(5),
                SettleAt = 5 + 15 * q(7), Apex = 6.1 + 1.8 * q(11), ApexAt = 35 + 22 * q(13) };
            var newGuide = guide with { Line = i % 7 == 0 ? null : lines with { Second = second },
                Adoption = .25 + .75 * q(17), Damping = guide.Damping + 2.7 * q(19), Preview = guide.Preview + 3 * q(23),
                Drive = guide.Drive! with { Onset = 10 + 20 * q(29), PeakKph = 89 + 12 * q(31),
                    NextEntryKph = 77 + 3 * q(37), Coast = 1.7 + q(41) } };
            var plan = Candidate48(id, newGuide, i + 333, 90 + 10 * q(43), 81 + 7 * q(47)) with
                { Guide = newGuide, Mode = i % 2 == 0 ? Guidance48.Legacy : Guidance48.MeasuredExit };
            var suffix = Run48(lab, g, basis, at, plan, model, w.Finish);
            var completed = Join48(source, suffix, root.Seed, first + 1, cut + 1, limits[cut - first]);
            var seed = new SearchSeed48($"same reached 100.99 km/h slide, recovery at {at.Seed.Distance:F2} m",
                known.Trial.Metrics.PeakKph!.Value, root, w);
            var archive = Capture48(lab, g, seed, plan, completed);
            Save(saved, archive, true);
            Console.WriteLine($"{id}: {archive.Trial.Metrics.End:F2} m, peak {archive.Trial.Metrics.PeakKph:F2}, {archive.Trial.Metrics.Stop}");
            return archive.Trial;
        }).ToArray();
        CompleteRecourse48(lab, g, output, "recovery", directory, receipts);
    }
}
