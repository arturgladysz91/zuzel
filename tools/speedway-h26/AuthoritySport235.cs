using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Tune235(string Technique, double Drive, double ReleaseLead, double PrepareLead,
        double Forward, double Lateral, double Vertical, double Bank, double Width, double SlideDrive, double Recovery);
    private sealed record Trial235(string Id, string? Parent, Tune235 Tune, Checkpoint38 Seed, int RootGroup,
        Metrics48 First, Metrics48? Second, Interval235[] Horizons, CorridorReceipt234 Corridor,
        double? MainReleaseStation, double? MainReleaseSpeed, double? MainReleaseFraction, double? MainReleaseOuter,
        double? MainReleaseBefore, double? MainReleaseAfter, double PowerAndInwardMeters, double ControllerCpu,
        double PlantCpu, JsonTiming234 Timing, string Commands, bool Exact);

    private static void Sport235(Lab38 lab, Geometry215 g, Window48 w, Control235[] controls, string output)
    {
        var controlTape = Tape234(Source234(lab, "runtime/C-runtime.json.gz"));
        var control = Replay48(lab, g, controlTape);
        var basis = Basis233(lab);
        var guide = Autonomous48(lab).Proposal;
        var historical = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var envelope = Envelope233(lab);
        var reviews = Reviews48(control, controlTape.Clock).ToArray();
        Start47 At(double target) => AtReview48(control, controlTape.Clock,
            reviews.MinBy(i => Math.Abs(control.Motion.Flight.Distances[i] - target)));
        var roots = new[] { At(w.Exit - 29), At(w.Exit - 10), At(w.Exit), At(w.Exit + 15),
            Review234(controls[0].Run, controls[0].Tape, ForkTime235 - 2 * Cadence38) };
        var baselineWindow = w with { Start = roots[0].Seed.Distance };
        var baselineClock = End229(roots[0].Clock, roots[0].Seed.State.Time + 27, w.Finish);
        var neutral = RunLine47(lab, g, basis, roots[0] with { Clock = baselineClock }, guide, w.Finish);
        var neutralTape = Capture229(lab, g, "matched-refine-10", baselineClock, neutral);
        var neutralReplay = Replay48(lab, g, neutralTape);
        var neutralMetrics = Observe48(g, neutralReplay, baselineWindow);
        Save(Path.Combine(output, "matched-refine-10.json.gz"), new { Tape = neutralTape, CommandOnly = true,
            Metrics = neutralMetrics, Profile = Profile235(lab, g, neutralReplay.Motion.Flight, 10) }, true);
        var stages = new[] { "posture", "technique", "continuation" };
        Trial235[] pool = [];
        foreach (var stage in stages)
        {
            Directory.CreateDirectory(Path.Combine(output, stage));
            var parents = pool;
            var rows = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(i =>
            {
                double U(int radix) => Radical47(i + 1, radix);
                int group = stage == "posture" ? i % roots.Length : 0;
                var parent = stage == "continuation" ? parents[i % parents.Length] : null;
                string technique = parent?.Tune.Technique ?? "ABCD"[i % 4].ToString();
                var tune = parent is null ? new Tune235(technique, .48 + .52 * U(2),
                    12 + 37 * U(3), 27 + 32 * U(5), .035 + .175 * U(7),
                    -.065 + .13 * U(11), -.07 + .115 * U(13), .04 + .30 * U(17),
                    .62 * U(19), technique is "C" or "D" ? .19 + .51 * U(23) : .03 + .21 * U(23), .20 + .75 * U(29))
                    : parent.Tune with
                    {
                        Drive = Math.Clamp(parent.Tune.Drive + .32 * (U(2) - .38), .28, 1),
                        ReleaseLead = Math.Clamp(parent.Tune.ReleaseLead + 21 * (U(3) - .48), 9, 56),
                        PrepareLead = Math.Clamp(parent.Tune.PrepareLead + 18 * (U(5) - .42), 18, 68),
                        Forward = Math.Clamp(parent.Tune.Forward + .12 * (U(7) - .48), 0, .22),
                        Bank = Math.Clamp(parent.Tune.Bank + .21 * (U(11) - .42), 0, .47),
                        Width = Math.Clamp(parent.Tune.Width + .40 * (U(13) - .37), 0, .87),
                        SlideDrive = Math.Clamp(parent.Tune.SlideDrive + .39 * (U(17) - .49), .0, .8),
                        Recovery = Math.Clamp(parent.Tune.Recovery + .52 * (U(19) - .5), 0, 1)
                    };
                var root = roots[group];
                string id = $"{stage}-{i:00}";
                var plant = Carrier234(lab);
                bool linked = stage == "continuation" && i >= 44;
                var first = w with { Start = root.Seed.Distance };
                var second = Shift231(first, 1) with { Start = w.Finish };
                double finish = linked ? second.Finish : first.Finish;
                double time = root.Seed.State.Time + (stage == "posture" ? 2 : linked ? 30 : 18);
                var clock = End229(root.Clock, time, finish);
                var policy = historical with { Id = id, Mode = Guidance48.Legacy, Guide = guide with { Drive = null },
                    EntryLead = tune.PrepareLead };
                var run = Run48(lab, plant, basis, root with { Clock = clock }, policy, envelope, finish,
                    intervention: Adjust, outsideLine: (at, _) => s => Line(s));
                var tape = Capture229(lab, plant, id, clock, run);
                var replay = Replay48(lab, plant, tape);
                var f = replay.Motion.Flight;
                var metric = Observe48(plant, replay, first) with { Stop = run.Motion.Flight.Stop };
                var profile = Profile235(lab, plant, f, 8);
                var drop = profile.Zip(profile.Skip(1)).Where(x => x.Second.Station >= w.Exit &&
                    x.Second.Station <= w.Entry + 10 && x.First.Drive - x.Second.Drive >= .12)
                    .OrderByDescending(x => x.First.Drive - x.Second.Drive).FirstOrDefault();
                double? fraction = null;
                if (drop.Second is { } reduce)
                {
                    var row = f.Steps.First(x => x.After.Time == reduce.Time);
                    var road = lab.Course.Mark(row.After, plant).Road;
                    fraction = road.OffsetMeters / Frame.PhysicalWidthMeters(road);
                }
                var overlap = f.Steps.Select((r, n) => (r, n)).Where(x => f.Distances[x.n] >= w.Exit &&
                    f.Distances[x.n] < w.Entry && x.r.Before.Command.Bike.Drive >= .50 &&
                    Inward229(plant, x.r) >= .9 && x.r.After.Momentum.Plane.Norm > x.r.Before.Momentum.Plane.Norm)
                    .Sum(x => (x.r.After.Center - x.r.Before.Center).Plane.Norm);
                var trial = new Trial235(id, parent?.Id, tune, root.Seed, group, metric,
                    linked ? Observe48(plant, replay, second) : null, Intervals235(lab, plant, root.Seed, f),
                    Corridor234(lab, plant, replay, first), drop.Second?.Station, drop.Second?.Kph, fraction,
                    drop.Second?.Outer, drop.First?.Drive, drop.Second?.Drive, overlap,
                    run.ControllerCpu, run.IntegrationCpu, Timing234(run.Decisions),
                    Hash46(tape.Tape.Skip(root.Queue.Length)), true);
                Save(Path.Combine(output, stage, id + ".json.gz"), new { Trial = trial, Tape = tape, Profile = profile,
                    CommandOnly = true, Rejected = DescribeRejection45(plant, run.Rejected) }, true);
                Console.WriteLine($"{id}: {metric.PeakKph:F2} km/h at peak, {metric.End:F2} m, {metric.Stop}");
                return trial;

                double Line(double s)
                {
                    double local = s;
                    while (linked && local >= w.Finish) local -= Half44;
                    double fromExit = local - w.Exit, toEntry = w.Entry - local;
                    double pushOutside = Smooth37((fromExit + 27) / 32) * Smooth37((toEntry - 9) / 31);
                    return Lane44(lab, basis.Route, s) + tune.Width * pushOutside;
                }

                RollReference36 Adjust(ReferenceContext44 at, RollReference36 current)
                {
                    // Let the existing inverse independently re-solve steering and rider motion after every accepted review.
                    double s = at.Station;
                    while (linked && s >= w.Finish) s -= Half44;
                    double fromExit = s - w.Exit, toEntry = w.Entry - s;
                    if (s >= w.NextExit - 6 || (linked && s < w.Exit - 40)) return current;
                    double preparation = Smooth37((tune.PrepareLead + 16 - toEntry) / 22) *
                        (1 - Smooth37((-toEntry - 16) / 40));
                    double band = Smooth37((tune.PrepareLead - toEntry) / 23) * (1 - Smooth37((-toEntry - 5) / 36));
                    double approach = Smooth37((fromExit + 8) / 16) * Smooth37((toEntry - tune.ReleaseLead + 7) / 14);
                    double throttle = tune.Drive * (1 - .11 * Math.Min(at.Rescue, 5));
                    double follow = Smooth37((tune.ReleaseLead - toEntry) / 14) *
                        (1 - Smooth37((-toEntry - 24) / 40));
                    double powered = tune.SlideDrive * (1 - .12 * Math.Min(at.Rescue, 5));
                    double drive = current.Drive + approach * (throttle - current.Drive);
                    drive += follow * (powered - drive) * (.55 + .43 * tune.Recovery);
                    var posture = current.Rider;
                    if (tune.Technique != "A")
                    {
                        double reach = preparation * (1 - .10 * Math.Min(at.Rescue, 5));
                        posture = new(posture.X + reach * (tune.Forward - posture.X), posture.Y + reach * tune.Lateral,
                            posture.Z + reach * tune.Vertical);
                    }
                    double bank = current.Roll;
                    if (tune.Technique is "B" or "C" or "D")
                    {
                        double stable = 1 - Smooth37((Math.Abs(at.RollRate) - .65) / .95);
                        bank -= tune.Bank * band * stable * (1 - .12 * Math.Min(at.Rescue, 5));
                    }
                    return current with
                    {
                        Roll = Math.Clamp(bank, -.86, .72), Drive = (float)Math.Clamp(drive, 0, 1),
                        Rider = new(Math.Clamp(posture.X, -.22, .22), Math.Clamp(posture.Y, -.20, .20), Math.Clamp(posture.Z, -.18, .18))
                    };
                }
            }).ToArray();
            var unique = rows.GroupBy(x => (x.RootGroup, x.Commands)).Select(x => x.First()).ToArray();
            Save(Path.Combine(output, stage + ".json"), new { Stage = stage, Roots = roots.Select(r => r.Seed),
                Neutral = neutralMetrics, Total = rows.Length, Unique = unique.Length, Trials = unique });
            if (stage == "technique")
            {
                var complete = unique.Where(x => x.First.Completed).OrderByDescending(x => x.First.PeakKph).Take(4)
                    .Concat(unique.Where(x => x.First.Completed).OrderBy(x => x.First.Seconds).Take(3));
                var incomplete = unique.Where(x => !x.First.Completed).OrderByDescending(x => x.First.End)
                    .Take(5).Concat(unique.Where(x => !x.First.Completed).OrderByDescending(x => x.First.PeakKph).Take(4));
                pool = complete.Concat(incomplete).DistinctBy(x => x.Id).ToArray();
            }
        }
    }
}
