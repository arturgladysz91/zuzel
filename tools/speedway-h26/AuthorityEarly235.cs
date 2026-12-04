namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Early235(Lab38 lab, Geometry215 g, Window48 w, Control235 witness, string output)
    {
        var c = Tape234(Source234(lab, "runtime/C-runtime.json.gz"));
        var runC = Replay48(lab, g, c);
        var indices = Reviews48(runC, c.Clock).ToArray();
        var starts = new[] { w.Exit - 29, w.Exit - 10, w.Exit, w.Exit + 15 }
            .Select(target => AtReview48(runC, c.Clock,
                indices.MinBy(i => Math.Abs(runC.Motion.Flight.Distances[i] - target))))
            .Append(Review234(witness.Run, witness.Tape, ForkTime235 - 2 * Cadence38)).ToArray();
        var baseline = Basis233(lab);
        var neutral = Autonomous48(lab).Proposal;
        var historical = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var envelope = Envelope233(lab);
        var rows = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(i =>
        {
            int group = i / 12;
            var at = starts[group];
            var plant = Carrier234(lab);
            double forward = new[] { 0, .068, .14, .22 }[i % 4];
            double drive = new[] { .75, .90, 1 }[(i / 4) % 3];
            string id = $"early-{group}-{i % 12:00}";
            var plan = historical with { Id = id, Guide = neutral with { Drive = null }, Mode = Guidance48.Legacy };
            var clock = End229(at.Clock, at.Seed.State.Time + 2.75, w.Finish);
            var active = Run48(lab, plant, baseline, at with { Clock = clock }, plan, envelope, w.Finish,
                intervention: (ctx, r) =>
                {
                    double distance = ctx.Station;
                    double applied = Smooth37((distance - w.Exit + 3) / 9) *
                        Smooth37((w.Entry - 16 - distance) / 14) * (1 - .12 * Math.Min(ctx.Rescue, 5));
                    double staging = 1 - Smooth37((distance - (w.Entry - 14)) / 22);
                    double x = forward > 0 ? r.Rider.X + staging * (forward - r.Rider.X) : r.Rider.X;
                    return r with
                    {
                        Drive = (float)Math.Clamp(r.Drive + applied * (drive - r.Drive), 0, 1),
                        Rider = r.Rider with { X = Math.Clamp(x, -Command215.MaximumForwardTarget, Command215.MaximumForwardTarget) }
                    };
                });
            var tape = Capture229(lab, plant, id, clock, active);
            var replay = Replay48(lab, plant, tape);
            var f = replay.Motion.Flight;
            var profile = Profile235(lab, plant, f, 8);
            var powered = profile.Where(s => s.Station >= w.Exit && s.Station < w.Entry && s.Drive >= .70).ToArray();
            var row = new { Id = id, RootGroup = group, at.Seed, Forward = forward, Drive = drive,
                End = f.Final, Stop = active.Motion.Flight.Stop, Metrics = Observe48(plant, replay, w with { Start = at.Seed.Distance }),
                Horizons = Intervals235(lab, plant, at.Seed, f), Corridor = Corridor234(lab, plant, replay, w),
                Powered = powered.Length == 0 ? null : new
                {
                    Samples = powered.Length, First = powered[0], Last = powered[^1],
                    MeanLoad = powered.Average(s => s.FrontNormal), MeanReserve = powered.Average(s => s.FrontInwardReserve),
                    MeanYawBand = powered.Average(s => s.FrontYawBand), MeanRollBand = powered.Average(s => s.FrontRollBand),
                    MeanCurvature = powered.Average(s => s.Curvature), MeanRiderX = powered.Average(s => s.RiderActual.X),
                    MeanRiderMomentumX = powered.Average(s => s.RiderMomentum.X), MeanDrive = powered.Average(s => s.Drive),
                    MeanAcceleration = powered.Average(s => s.AlongAcceleration), PeakKph = powered.Max(s => s.Kph)
                }, Exact = true, Commands = Hash46(tape.Tape.Skip(at.Queue.Length)) };
            Save(Path.Combine(output, id + ".json.gz"), new { Row = row, Tape = tape, Profile = profile, CommandOnly = true }, true);
            Console.WriteLine($"{id}: {row.End.Distance:F2} m, {row.Stop}");
            return row;
        }).ToArray();
        var unique = rows.GroupBy(r => (r.RootGroup, r.Commands)).Select(x => x.First()).ToArray();
        Save(Path.Combine(output, "results.json"), new { Total = rows.Length, Unique = unique.Length, Trials = unique });
    }
}
