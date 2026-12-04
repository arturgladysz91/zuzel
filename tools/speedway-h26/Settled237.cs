namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Settled237(Lab38 lab, string output, string carrierFile)
    {
        var g = Carrier234(lab);
        var source = Load236(lab, "settled-A-0", carrierFile, g);
        var full = source.Replay.Motion.Flight;
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = source.Tape.Seed.Distance };
        var next = Shift231(w, 1) with { Start = w.Finish };
        var total = next with { Start = w.Start };
        var basis = Basis233(lab);
        var line = Autonomous48(lab).Proposal;
        var policy = Original229(lab, "recovery", "recovery-21").Trial.Plan with { Guide = line with { Drive = null },
            Mode = Guidance48.Legacy };
        var envelope = Envelope233(lab);
        var cuts = new[] { next.Exit + 5, next.Exit + 17, next.Exit + 29 }.Select(station =>
            Reviews48(source.Replay, source.Tape.Clock).MinBy(i => Math.Abs(full.Distances[i] - station))).ToArray();
        var minima = PrefixMinima48(lab, g, full, 0);
        var staged = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(Evaluate).ToArray();
        var result = staged.GroupBy(t => (t.Row.Plan.Fork, t.Row.Commands)).Select(s => s.First()).ToArray();
        var archives = result.OrderBy(x => x.Row.LinkedSeconds ?? double.PositiveInfinity).ThenByDescending(x => x.Row.End)
            .Take(3).Concat(result.OrderByDescending(x => x.Row.Second.PeakKph).Take(2))
            .DistinctBy(x => x.Row.Plan.Id).ToArray();
        foreach (var x in archives)
        {
            var id = x.Row.Plan.Id;
            var replay = ReplayCanonical46(lab, g, new ReferenceTape46(id, x.Seed, x.Commands, x.Clock.RawEnd!.Value,
                x.Clock.FinishMeters, "settled exact C recourse"), x.Clock, controllerStop: x.Refusal);
            var tape = Capture229(lab, g, id, x.Clock, replay) with { RefusalTime = x.Refusal };
            var verify = Replay48(lab, g, tape);
            if (verify.Motion.Flight.Final != x.End || verify.Motion.Flight.Steps.Length != x.Row.Steps)
                throw new InvalidDataException("Settled exact C recourse replay drift.");
            var trace = RecordC236(lab, g, verify.Motion.Flight, x.Seed, next, 10);
            Save(Path.Combine(output, id + ".json.gz"), new { x.Row, Tape = tape, trace.Profile, trace.Score,
                CommandOnly = true, Replayed = Digest46(lab, g, x.Clock, verify) }, true);
        }
        Save(Path.Combine(output, "trials.json"), new { Proposals = staged.Length, Unique = result.Length,
            Source = source.Tape.Name, Roots = cuts.Select(i => new Checkpoint38(full.Steps[i].After, full.Distances[i])),
            Trials = result.Select(x => x.Row), Archived = archives.Select(x => x.Row.Plan.Id) });
        Console.WriteLine($"Settled recourse: {result.Length} unique, {result.Count(x => x.Row.Second.Completed)} complete, high {result.Max(x => x.Row.Second.PeakKph):F2}");

        ExitRun237 Evaluate(int i)
        {
            var plant = Carrier234(lab);
            double U(int radix) => Radical47(i + 1, radix);
            int k = i % cuts.Length, cut = cuts[k];
            var at = AtReview48(source.Replay, source.Tape.Clock, cut);
            var clock = End229(at.Clock, source.Tape.Seed.State.Time + 26, next.Finish);
            at = at with { Clock = clock };
            string id = $"settled-{i:00}";
            bool direct = i >= 36;
            var tune = new ExitTune237(id, direct ? "B" : "D", k, 14 + 31 * U(3), .53 + .47 * U(2),
                0, 0, 0, .05 + .13 * U(5), .013 * (U(7) - .48), .15 + .35 * U(11), .20 + .75 * U(13));
            CanonicalRun46 suffix;
            if (direct)
            {
                double activation = at.Seed.State.Time;
                var planned = source.Tape.Tape.Where(q => q.Requested >= activation - ReviewTolerance46).ToArray();
                var pulse = new Pulse236(.19 + 1.0 * U(17), .32 + .75 * U(19), .035 + .64 * U(2), tune.Steering,
                    new((tune.Forward - .075) * .35, -.012 * U(5), -.012 * U(7)), 0);
                var exit = new Pulse236(5.5 + 2.8 * U(23), .22 + .70 * U(29), .10 + .34 * U(31),
                    tune.Steering * .18, new(.012, 0, 0), 0);
                var queue = new List<Activation215>(at.Queue);
                queue.AddRange(planned.Select(c => c with { Command = Perturb236(c.Command, c.Requested - activation, [pulse, exit], true) }));
                suffix = Shoot236(lab, plant, at, clock, id, queue.ToArray());
            }
            else
            {
                suffix = Run48(lab, plant, basis, at, policy with { Id = id }, envelope, next.Finish,
                    intervention: (refAt, r) =>
                    {
                        double reach = next.Entry - refAt.Station;
                        double beta = Difference38(Heading38(refAt.State), refAt.Body.Road.Heading);
                        double edge = Outer231(lab, plant, refAt.State);
                        double safe = Smooth37((edge - .74) / 1.2) * (1 - .75 * Smooth37((-beta - .022) / .12));
                        double torque = safe * Smooth37((reach - tune.ReleaseLead + 7) / 16) *
                            (1 - .16 * Math.Min(5, refAt.Rescue));
                        double prepare = Smooth37((tune.ReleaseLead + 5 - reach) / 24) * (1 - Smooth37((-reach - 9) / 35));
                        double drive = r.Drive + torque * (tune.Drive - r.Drive);
                        drive += .48 * prepare * (.17 * tune.Recovery - drive);
                        return r with { Drive = (float)Math.Clamp(drive, 0, 1),
                            Rider = r.Rider with { X = Math.Clamp(r.Rider.X + .8 * (torque + prepare) *
                                (tune.Forward - r.Rider.X), -.22, .22) } };
                    });
            }
            var run = Join48(source.Replay, suffix, source.Tape.Seed, 0, cut + 1, minima[cut]);
            var f = run.Motion.Flight;
            var second = Observe48(plant, run, next) with { Stop = f.Stop };
            var row = new ExitResult237(tune, Observe48(plant, run, w), second, Observe48(plant, run, total).Seconds,
                f.Stop, Hash46(suffix.Motion.Tape.Skip(at.Queue.Length)), f.Final.Distance,
                f.Final.State.Time - source.Tape.Seed.State.Time, f.Steps.Length);
            return new(row, source.Tape.Seed, run.Motion.Tape, clock, ControllerStop46(suffix), f.Final);
        }
    }
}
