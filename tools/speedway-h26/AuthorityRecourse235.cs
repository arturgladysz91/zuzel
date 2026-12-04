namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Recourse235(Lab38 lab, Geometry215 g, Window48 reference, Control235 successful, string output, bool trim = false)
    {
        var w = reference with { Start = successful.Tape.Seed.Distance };
        var baseline = ReadPlain214<Speed232Result[]>(Source46(lab, 232, "speed-B.json"))
            .Single(x => x.SourceBandKph == 100 && x.Plan.Id == "B-100-0").Plan;
        var recovery = Original229(lab, "recovery", "recovery-21").Trial.Plan;
        var basis = Basis233(lab);
        var envelope = Envelope233(lab);
        var original = successful.Run.Motion.Flight;
        var indices = Reviews48(successful.Run, successful.Tape.Clock).Where(i => original.Distances[i] < w.Entry).ToArray();
        var minima = PrefixMinima48(lab, g, original, 0);
        var branches = Enumerable.Range(0, 60).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(i =>
        {
            double U(int radix) => Radical47(i + 1, radix);
            var plant = Carrier234(lab);
            string id = $"{(trim ? "trim" : "fork")}-{i:00}";
            string technique = "ABCD"[i % 4].ToString();
            double startingAt = 420 + 8.5 * U(2);
            int cut = indices.MinBy(n => Math.Abs(original.Distances[n] - startingAt));
            var root = AtReview48(successful.Run, successful.Tape.Clock, cut);
            double forward = .05 + .17 * U(3), boostUntil = 430 + (i < 16 ? 7 : i < 36 ? 14 : 27) * U(5);
            double throttle = .42 + .58 * U(7), early = 3 + 19 * U(11), lateral = .04 * (U(13) - .5),
                vertical = -.035 + .05 * U(17), lean = (i < 16 ? .037 : .12) * U(19), recoveryAt = 26 + 25 * U(23);
            if (trim)
            {
                boostUntil = 429.68 + (i < 24 ? 3.5 : 12) * U(5);
                throttle = .26 + .64 * U(7);
                recoveryAt = 36;
                lean *= .35;
                lateral *= .40;
                vertical *= .40;
            }
            var policy = trim ? baseline with { Id = id,
                EntryLead = baseline.EntryLead + (i == 0 ? 0 : 4 * (U(29) - .45)),
                Direction = baseline.Direction * (i == 0 ? 1 : .95 + .13 * U(31)) } : baseline with
            {
                Id = id, EntryLead = baseline.EntryLead + (i < 16 ? 2 : 13) * (U(29) - .5),
                Direction = baseline.Direction * (.86 + .30 * U(31)),
                CoastFraction = Math.Clamp(baseline.CoastFraction + .19 * (U(37) - .5), 0, 1),
                Guide = baseline.Guide with { Damping = baseline.Guide.Damping + 1.6 * (U(41) - .5) }
            };
            var clock = End229(root.Clock, root.Seed.State.Time + 18, w.Finish);
            var local = Run48(lab, plant, basis, root with { Clock = clock }, policy, envelope, w.Finish,
                periodic: (at, _) => at.Distance >= w.Entry + recoveryAt ? recovery : policy, intervention: Adjust);
            var run = Join48(successful.Run, local, successful.Tape.Seed, 0, cut + 1, minima[cut]);
            var tape = Capture229(lab, plant, id, clock, run);
            var replay = Replay48(lab, plant, tape);
            var f = replay.Motion.Flight;
            var metrics = Observe48(plant, replay, w) with { Stop = local.Motion.Flight.Stop };
            var shadow = metrics.Completed ? null : DirectContinuation();
            var profile = Profile235(lab, plant, f, 8);
            var reductions = profile.Zip(profile.Skip(1)).Where(x => x.Second.Station >= w.Exit &&
                x.Second.Station < w.Entry && x.First.Drive - x.Second.Drive > .12)
                .OrderByDescending(x => x.First.Drive - x.Second.Drive).Select(x => new
                { x.Second.Station, x.Second.X, x.Second.Y, x.Second.Outer, x.Second.Kph, From = x.First.Drive, To = x.Second.Drive }).ToArray();
            var row = new { Id = id, Technique = technique, root.Seed, Tune = new { startingAt, forward, boostUntil, throttle,
                early, lateral, vertical, lean, recoveryAt }, Metrics = metrics,
                Horizons = Intervals235(lab, plant, root.Seed, local.Motion.Flight),
                Corridor = Corridor234(lab, plant, replay, w), MainRelease = reductions.FirstOrDefault(),
                Shadow = shadow, Exact = true, Commands = Hash46(tape.Tape.Skip(root.Queue.Length)),
                ControllerCpu = local.ControllerCpu, PlantCpu = local.IntegrationCpu, Timing = Timing234(local.Decisions) };
            Save(Path.Combine(output, id + ".json.gz"), new { Row = row, Tape = tape, Profile = profile, CommandOnly = true,
                Rejection = DescribeRejection45(plant, local.Rejected) }, true);
            Console.WriteLine($"{id}: {metrics.PeakKph:F2} km/h at peak, {metrics.End:F2} m, {metrics.Stop}");
            return row;

            RollReference36 Adjust(ReferenceContext44 at, RollReference36 r)
            {
                if (at.Station >= w.Entry + recoveryAt) return r;
                if (trim && i == 0) return r;
                double before = boostUntil - at.Station;
                double posture = Smooth37((at.Station - startingAt + early) / (early + 4)) *
                    (1 - Smooth37((at.Station - w.Entry - 9) / 30));
                double power = Smooth37((before + 4) / 7) * (1 - .13 * Math.Min(at.Rescue, 5));
                if (trim) power *= .07 + (i < 24 ? .25 : .88) * U(43);
                double drive = r.Drive + power * (Math.Max(r.Drive, throttle) - r.Drive);
                if (technique is "C" or "D")
                    drive += (technique == "C" ? .19 : .29) * Smooth37((6 - before) / 13) *
                        (1 - Smooth37((at.Station - w.Entry - 7) / 29)) * (1 - .13 * Math.Min(at.Rescue, 5)) * (trim ? .23 : 1);
                double bank = r.Roll;
                if (technique != "A")
                    bank -= lean * Smooth37((early + 3 - before) / (early + 6)) *
                        (1 - Smooth37((at.Station - w.Entry - 1) / 20));
                if (trim) posture *= .35 + .35 * U(47);
                return r with
                {
                    Drive = (float)Math.Clamp(drive, 0, 1),
                    Roll = Math.Clamp(bank, -.86, .72),
                    Rider = technique == "A" ? r.Rider : new(Math.Clamp(r.Rider.X + posture * (forward - r.Rider.X), -.22, .22),
                        Math.Clamp(r.Rider.Y + lateral * posture, -.20, .20), Math.Clamp(r.Rider.Z + vertical * posture, -.18, .18))
                };
            }

            Certificate234[]? DirectContinuation()
            {
                var physical = local.Motion.Flight;
                if (!physical.Stop.Contains("exhaustion", StringComparison.Ordinal)) return null;
                var at = physical.Final;
                return new[] { -.022, -.008, 0, .008, .022 }.Select(turn =>
                {
                    var prior = at.State.Command;
                    var cmd = prior with { Bike = new((float)Math.Clamp(prior.Bike.SteeringRadians + turn, -.37, .37), .12f),
                        Target = prior.Target with { X = Math.Clamp(prior.Target.X + .035, -.22, .22) } };
                    var replayClock = End229(clock, at.State.Time + .25);
                    var queue = Submit38(at, local.Motion.Tape.Where(q => q.Requested < at.State.Time - ReviewTolerance46).ToArray(), cmd);
                    var world = new Propagator46(lab, plant, replayClock, at);
                    while (!world.Done) world.Advance(queue);
                    var flight = world.Result("direct-post-refusal", at, queue).Motion.Flight;
                    return CertificateFrom234(plant, flight with
                    {
                        Stop = flight.Final.State.Time >= at.State.Time + .25 - 1e-9 ? "verified interval" : flight.Stop
                    }, at.State);
                }).ToArray();
            }
        }).ToArray();
        var unique = branches.GroupBy(x => x.Commands).Select(x => x.First()).ToArray();
        Save(Path.Combine(output, "results.json"), new { Total = branches.Length, Unique = unique.Length,
            Baseline = Observe48(g, successful.Run, w), Trials = unique });
    }
}
