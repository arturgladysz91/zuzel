using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Plan231(string Id, double Lead, double Extra, double Settle, double TurnLead, double Drive,
        double Peak, double Apex, double Damping, string Technique, double ExitBoost = 0);
    private sealed record Review231(double Time, double Station, string Phase, string Limit, double Drive,
        double Inherited, double Kph, double Outer, double Outward, double Front, double? EnvelopeKph = null);
    private sealed record Run231(string Id, Plan231 Plan, string Source, Checkpoint38 Root, Checkpoint38 Fork,
        Metrics48 First, Metrics48[] Arcs, Corridor231[] Corridors, double ControllerCpu, double IntegrationCpu,
        bool ForecastRefusal, object? Rejected);

    private static void Alignment231(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        var g = lab.Geometry(true);
        var baseline = Original229(lab, "recovery", "recovery-21");
        var window = baseline.Trial.Window;
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var calibration = ReadPlain214<Envelope48>(Source46(lab, 228, "force-envelope.json"));
        var turn = Original229(lab, "turn-in", "turn-120-08").Trial.Plan;
        var exit = Original229(lab, "recovery", "recovery-01").Trial.Plan;
        if (arguments[0] == "witness")
        {
            foreach (string path in arguments.Skip(1))
            {
                var archive = Read199<JsonElement>(path);
                var tape = archive.GetProperty("Tape").Deserialize<Tape48>(Json)!;
                var run = Replay48(lab, g, tape);
                var ranges = archive.TryGetProperty("Ranges", out var rows) ? rows.Deserialize<Window48[]>(Json)! :
                    tape.Name.StartsWith("limit-", StringComparison.Ordinal) ? new[] { window, Shift231(window, 1) } : [window];
                Save231Witness(lab, g, output, tape, run, ranges);
            }
            return;
        }
        if (arguments[0] == "audit-base")
        {
            var tape = baseline.Tape;
            var run = Replay48(lab, g, tape);
            var f = run.Motion.Flight;
            var previous = Read199<ExitSource48>(Source46(lab, 227, "exit-90-matched.json.gz")).Top.Proposal;
            double startOfTurn = Original229(lab, "turn-in", "turn-120-08").Tape.Seed.Distance;
            var byTime = Reviews48(run, tape.Clock).ToDictionary(i => Clock46.Tick(f.Steps[i].After.Time));
            double recoveryAt = f.Distances[byTime.Values.MinBy(i => Math.Abs(f.Distances[i] - (window.Entry + 40)))];
            var events = tape.Tape.Skip(1).Select((command, i) => (command, prior: tape.Tape[i])).Where(ev =>
                ev.command.Requested > tape.Seed.State.Time && ev.prior.Command.Bike.Drive - ev.command.Command.Bike.Drive >= .10f)
                .Where(ev => byTime.ContainsKey(Clock46.Tick(ev.command.Requested))).Select(ev =>
                {
                    int index = byTime[Clock46.Tick(ev.command.Requested)];
                    var at = AtReview48(run, tape.Clock, index);
                    var plan = at.Seed.Distance < startOfTurn ? turn with { Mode = Guidance48.Legacy,
                        Guide = previous with { Drive = previous.Drive! with { Onset = 0, Diagnostic = true } } } :
                        at.Seed.Distance < recoveryAt ? turn : baseline.Trial.Plan;
                    var local = new List<DriveReview48>();
                    var one = Run48(lab, g, basis, at with { Clock = End229(tape.Clock, ev.command.Requested + .06) },
                        plan, calibration, window.Finish, driveAudit: local.Add);
                    var got = one.Motion.Tape.Length > at.Queue.Length ? one.Motion.Tape[at.Queue.Length] : (Activation215?)null;
                    return new { ev.prior, Recorded = ev.command, at.Seed.Distance, Speed = Speed38(at.Seed.State, g),
                        ActiveDrive = at.Seed.State.Command.Bike.Drive, Policy = plan.Id, Reconstructed = got,
                        ExactRequest = got is { } q && q.Command == ev.command.Command,
                        SameDrive = got is { } a && a.Command.Bike.Drive == ev.command.Command.Bike.Drive, Reviews = local };
                }).ToArray();
            Save(Path.Combine(output, "recovery-21-drive-audit.json"), events);
            return;
        }
        var results = arguments[0] switch
        {
            "corridor" => CorridorScreen(plateau: false),
            "plateau" => CorridorScreen(plateau: true),
            "turn" => TurnScreen(arguments[1]),
            "hybrid" => HybridScreen(speedScreen: false),
            "speed" => HybridScreen(speedScreen: true),
            "held" => HeldStraightScreen(),
            _ => throw new ArgumentException("Use corridor, plateau, held, turn <corridor-results> or hybrid.")
        };
        Save(Path.Combine(output, "results.json"), results);

        Run231[] CorridorScreen(bool plateau)
        {
            var earlier = Read199<ExitSource48>(Source46(lab, 227, "exit-90-matched.json.gz")).Top;
            var seed = HistoricalStart47(lab, g, Read199<Evidence39>(ArchivePath47(lab)), ArchiveClock47(lab), earlier.Start - 1e-8).Seed;
            var t = baseline.Tape;
            var clock = t.Clock;
            var trace = new ReferenceTape46("matched earlier corner", seed, t.Tape, clock.RawEnd!.Value, window.Finish, "Recovery-21");
            var replay = ReplayCanonical46(lab, g, trace, clock);
            var f = replay.Motion.Flight;
            if (f.Final != t.Expected.End || !f.Steps.Any(r => r.After == t.Seed.State))
                throw new InvalidOperationException("The extended prefix changed the Recovery-21 mechanical history.");
            var reviews = Reviews48(replay, clock).ToArray();
            int origin = reviews.Last(i => f.Distances[i] < window.Exit - 50);
            var plans = from lead in (plateau ? new[] { 10d, 4, -2, -7 } : [50d, 40, 30, 20])
                        from reserve in new[] { .20, .40, .70, 1.00 }
                        from i in Enumerable.Range(0, 4)
                        let id = plateau ? FormattableString.Invariant($"plateau-{lead:+00;-00;00}-{reserve * 100:000}-{i}")
                            : FormattableString.Invariant($"corridor-{lead:00}-{reserve * 100:000}-{i}")
                        select new Plan231(id,
                            lead, reserve, plateau ? 9 + i * 2 : i * 3 - 1, plateau ? 18 + i * 3 : 21 + i * 4,
                            .44 + i * .16, 105 + i * 5, .38 + i * .08, 2.7 + i, "B");
            return plans.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(p =>
            {
                int fork = reviews.Last(i => f.Distances[i] < window.Exit - p.Lead);
                return Run(p, "extended Recovery-21 prefix", replay, clock, origin, fork, window with { Start = f.Distances[origin] }, 1);
            }).ToArray();
        }

        Run231[] TurnScreen(string folder)
        {
            var screen = ReadPlain214<Run231[]>(Path.Combine(folder, "results.json"));
            var reached = screen.Where(r => r.Corridors[0].Alignment is not null)
                .OrderByDescending(r => r.Corridors[0].AccelerationMeters).Take(12).ToArray();
            bool diagnostic = reached.Length == 0;
            if (diagnostic) reached = screen.Where(r => r.Corridors[0].Nearest is not null)
                .OrderByDescending(r => r.Corridors[0].Nearest!.Station).Take(6).ToArray();
            var chosen = new[] { 100d, 105, 110, 115, 120 }.Select(band => reached.MinBy(r =>
                Math.Abs((r.Corridors[0].Alignment?.Kph ?? r.Corridors[0].Nearest!.Kph) - band))!)
                .DistinctBy(r => r.Id).Concat(reached).DistinctBy(r => r.Id).Take(4).ToArray();
            var roots = chosen.Select(r =>
            {
                var input = LoadTape(Path.Combine(folder, r.Id + ".json.gz"));
                var replay = Replay48(lab, g, input);
                var reviews = Reviews48(replay, input.Clock).ToArray();
                double station = r.Corridors[0].Alignment?.Station ?? r.Corridors[0].Nearest!.Station;
                int fork = reviews.FirstOrDefault(i => replay.Motion.Flight.Distances[i] >= station, reviews[^1]);
                return (r, input, replay, fork);
            }).ToArray();
            var proposals = from i in Enumerable.Range(0, 60)
                            let root = roots[(i / 5) % roots.Length] let t = "ABCDE"[i % 5].ToString()
                            let k = i / 5 let q = Radical47(k + 1, 3)
                            select (root, root.r.Plan with { Id = $"turn-{i:00}-{t}", TurnLead = 18 + 24 * q,
                                Apex = .30 + .46 * Radical47(k + 1, 5), Peak = 100 + 5 * (k % 5),
                                Damping = 2.4 + 3 * Radical47(k + 1, 7), Technique = t, ExitBoost = .17 * q });
            return proposals.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
                Run(job.Item2, (diagnostic ? "unsettled diagnostic/" : "settled/") + job.root.r.Id, job.root.replay,
                    job.root.input.Clock, -1, job.root.fork, window with { Start = job.root.input.Seed.Distance }, 1)).ToArray();
        }

        Run231[] HybridScreen(bool speedScreen)
        {
            var references = new[] { "limit-17-855", "limit-17-875" }.Select(id =>
            {
                var t = LoadTape(Source46(lab, 229, "limit/" + id + ".json.gz"));
                var source = Replay48(lab, g, t);
                var f = source.Motion.Flight;
                var w = Shift231(window, 2);
                var forks = new[] { -5d, 5, 20 }.Select(offset => Reviews48(source, t.Clock).Last(i => f.Distances[i] < w.Exit + offset)).ToArray();
                return (id, t, source, forks, w);
            }).ToArray();
            var plans = from x in references from i in Enumerable.Range(0, 30)
                        let q = Radical47(i + 1, 3)
                        select (x, i, new Plan231($"{(speedScreen ? "speed" : "hybrid")}-{x.id[^3..]}-{i:00}", 20, .7,
                            speedScreen ? 14 + 12 * Radical47(i + 1, 13) : 7, 20 + 15 * q,
                            .52 + .42 * Radical47(i + 1, 5), (speedScreen ? 108 : 102) + 15 * q, .35 + .30 * Radical47(i + 1, 7),
                            2 + 5 * Radical47(i + 1, 11), "ABCDE"[i % 5].ToString(), .10 + .30 * q));
            return plans.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
                Run(job.Item3, job.x.id, job.x.source, job.x.t.Clock, -1, job.x.forks[job.i % 3], job.x.w, 2, hybrid: true)).ToArray();
        }

        Run231[] HeldStraightScreen()
        {
            var sources = new[] { "screen/recovery-21", "focus/focused-925-0", "refine/settled-E-free-line-75-0" }.Select(id =>
            {
                var input = LoadTape(Source46(lab, 230, id + ".json.gz"));
                var replay = Replay48(lab, g, input);
                var f = replay.Motion.Flight;
                var available = Reviews48(replay, input.Clock).Where(i => f.Distances[i] >= window.Exit + 12 &&
                    f.Distances[i] <= window.Entry - 29).ToArray();
                int fork = available.MinBy(i =>
                {
                    var s = f.Steps[i].After;
                    var road = lab.Course.Mark(s, g).Road;
                    return Math.Abs(Outward231(s, g, road.Heading)) + .45 * Math.Abs(RollRate36(s, g.Motion(s).BodyRate)) +
                        .6 * Math.Max(0, .83 - (road.OffsetMeters + 1) / Frame.PhysicalWidthMeters(road)) * 12;
                });
                return (id, input, replay, fork);
            }).ToArray();
            var proposals = from source in sources.Select((s, i) => (s, i)) from hold in new[] { 15d, 21, 25, 30 }
                            from drive in new[] { .34, .48, .62, .76, .9 }
                            select (source, new Plan231(FormattableString.Invariant($"held-{source.i}-{hold:00}-{drive * 100:00}"),
                                20, .40, hold, 18, drive, 114, .54, 4.2, "B"));
            return proposals.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
                Run(job.Item2, "held physical state/" + job.source.s.id, job.source.s.replay, job.source.s.input.Clock,
                    -1, job.source.s.fork, window, 1)).ToArray();
        }

        Run231 Run(Plan231 p, string name, CanonicalRun46 preceding, ClockPlan46 inherited, int origin, int cut,
            Window48 initialWindow, int arcs, bool hybrid = false)
        {
            var f = preceding.Motion.Flight;
            var root = origin < 0 ? preceding.Motion.Seed : new Checkpoint38(f.Steps[origin].After, f.Distances[origin]);
            var at = AtReview48(preceding, inherited, cut);
            var finalWindow = Shift231(initialWindow, arcs - 1);
            var clock = End229(inherited, at.Seed.State.Time + (arcs == 1 ? 18 : 27), finalWindow.Finish);
            int minimumFrom = Math.Max(0, origin);
            var prefix = PrefixMinima48(lab, g, f, minimumFrom)[cut - minimumFrom];
            var logs = new List<Review231>();
            bool settled = false, preparing = false;
            bool plateau = p.Id.StartsWith("plateau-", StringComparison.Ordinal) || name.Contains("plateau-", StringComparison.Ordinal);
            bool heldStraight = p.Id.StartsWith("held-", StringComparison.Ordinal);
            bool speedContinuation = p.Id.StartsWith("speed-", StringComparison.Ordinal);
            int previousCycle = 0;
            double initialOffset = lab.Course.Mark(at.Seed.State, g).Road.OffsetMeters;
            double target = 11 - (.50 + p.Extra + .45);
            bool inheritedPreparation = p.Technique == "A" && p.Id.StartsWith("turn-", StringComparison.Ordinal);
            var tuned = inheritedPreparation ? turn with { Id = p.Id } : turn with { Id = p.Id, EntryLead = p.TurnLead, PeakDemand = p.Peak,
                Guide = turn.Guide with { Damping = p.Damping, Preview = 1.5 + p.Apex * 4 } };
            var suffix = Run48(lab, g, basis, at with { Clock = clock }, tuned, calibration, finalWindow.Finish,
                periodic: Recovery, intervention: Control, outsideLine: Line);
            var combined = Join48(preceding, suffix, root, origin + 1, cut + 1,
                (Math.Min(prefix.Boundary, H36Footprint.Clearance(lab.Track, g, root.State)),
                 Math.Min(prefix.Ground, H36Footprint.GroundMargin(g, root.State))));
            return Save231(lab, g, output, p, name, clock, at.Seed, combined, initialWindow, arcs, logs);

            Plan48 Recovery(Checkpoint38 s, Forces215? forces)
            {
                double fromEntry = s.Distance - initialWindow.Entry;
                fromEntry -= Half44 * Math.Floor(fromEntry / Half44);
                if (fromEntry > 34 && fromEntry < lab.Bend.Length - 8 && forces is not null && forces.Front.Normal > 370 &&
                    Math.Abs(RollRate36(s.State, g.Motion(s.State).BodyRate)) < .95)
                    return hybrid && p.ExitBoost > .24 ? exit : baseline.Trial.Plan;
                return tuned;
            }

            Func<double, double> Line(Checkpoint38 s, Plan48 active)
            {
                var road = lab.Course.Mark(s.State, g).Road;
                double extent = OutwardExtent230(g, s.State, road.Heading);
                double vy = Outward231(s.State, g, road.Heading);
                double planned = Math.Min(target, 11 - .50 - p.Extra - extent - Math.Max(0, vy) * ReactionSeconds216);
                return reference =>
                {
                    double station = reference - lab.Bend.Entry;
                    double d = station - initialWindow.Exit;
                    var guide = active.Guide;
                    double old = guide.Line is { } known ? Lane48(lab, basis, guide, known, reference) : Lane44(lab, basis.Route, reference);
                    if (inheritedPreparation) return old;
                    double straight = initialWindow.Entry - initialWindow.Exit;
                    double turnAt = straight - p.TurnLead;
                    if (plateau && d < turnAt)
                        return Lerp44(old, planned, (d + Math.Max(0, p.Lead)) / (p.Settle + Math.Max(0, p.Lead)));
                    if (d < 0 && !hybrid)
                    {
                        double blend = Smooth37((d + p.Lead) / (p.Lead + Math.Max(1, p.Settle)));
                        return old + blend * (planned - old);
                    }
                    d -= Half44 * Math.Floor(d / Half44);
                    if (hybrid && d < straight) return old + .10 * Smooth37(d / 10) * (1 - Smooth37((d - turnAt) / 22)) * (planned - old);
                    if (d < turnAt)
                    {
                        double arrival = Smooth37((d + p.Lead) / (p.Lead + Math.Max(1, p.Settle)));
                        return d < 10 && station < initialWindow.Entry ?
                            old + arrival * (planned - old) : planned;
                    }
                    if (d < straight) return Lerp44(planned, old - .15, (d - turnAt) / p.TurnLead);
                    double bend = d - straight;
                    double apexAt = lab.Bend.Length * p.Apex;
                    double bump = Smooth37(bend / apexAt) * (1 - Smooth37((bend - apexAt) / (lab.Bend.Length - apexAt)));
                    double exitRun = Smooth37((bend - lab.Bend.Length + 24) / 24);
                    return old + (p.Technique == "E" ? .9 : .38) * bump + (target - initialOffset) * .10 * exitRun;
                };
            }

            RollReference36 Control(ReferenceContext44 c, RollReference36 incoming)
            {
                double angle = Difference38(Heading38(c.State), c.Body.Road.Heading);
                double outward = Outward231(c.State, g, c.Body.Road.Heading);
                double gap = Outer231(lab, g, c.State);
                if (inheritedPreparation)
                {
                    logs.Add(new(c.State.Time, c.Station, "Recovery-21 preparation", "inherited matched control",
                        incoming.Drive, incoming.Drive, c.Body.Speed * 3.6, gap, outward, c.FrontLoad, incoming.SpeedTargetKph));
                    return incoming;
                }
                double local = c.Station - initialWindow.Exit;
                int cycle = Math.Max(0, (int)Math.Floor((local + 20) / Half44));
                if (cycle != previousCycle) { settled = false; preparing = false; previousCycle = cycle; }
                local -= cycle * Half44;
                double toEntry = initialWindow.Entry - initialWindow.Exit - local;
                double requested = incoming.Drive;
                string reason = "inherited";
                double roll = incoming.Roll;
                bool ready = Math.Abs(outward) <= .95 && Math.Abs(angle) <= .043 && Math.Abs(c.RollRate) < .75 && c.FrontLoad >= 165;
                bool near = gap <= .50 + p.Extra + .75;
                if (local >= -5 && toEntry > 10 && ready && near) settled = true;
                double speed = c.Body.Speed * 3.6;
                if (heldStraight ? toEntry <= 16 || c.Station - at.Seed.Distance >= p.Settle :
                    local >= 14 && toEntry <= p.TurnLead + (speed > 105 ? 6 : 0)) preparing = true;
                if (c.Rescue > 0) reason = "canonical forecast rescue";
                else if (local >= -p.Lead && !preparing && toEntry > 14)
                {
                    double remaining = gap - .50 - p.Extra;
                    double budget = Math.Sqrt(2 * 3.6 * Math.Max(0, remaining - ReactionSeconds216 * Math.Max(0, outward)));
                    double error = target - c.Body.Road.OffsetMeters;
                    double desired = Math.Min(budget, Math.Clamp(.8 * error, -1.6, 2.0));
                    double scale = Smooth37((local + p.Lead) / 12);
                    if (heldStraight)
                    {
                        double acceleration = Math.Clamp(1.05 * (desired - outward), -2.0, 1.75);
                        double weight = Smooth37((c.Station - at.Seed.Distance + 1) / 5);
                        roll += weight * (Math.Atan(acceleration / Gravity216) - roll);
                        if (remaining > .35 && outward < 1.25 && c.FrontLoad > 155 && c.Aperture > .11 && speed < p.Peak)
                        { requested = Math.Max(requested, p.Drive * weight); reason = "matched-state corridor drive"; }
                    }
                    else if (plateau)
                    {
                        double acceleration = Math.Clamp((.95 + .12 * p.Damping) * (desired - outward), -2.6, 2.2);
                        double weight = Smooth37(Math.Max(0, local + 1) / 11);
                        roll += weight * (Math.Atan(acceleration / Gravity216) - roll);
                        if (local < 1) roll -= .028 * scale * (outward - desired);
                    }
                    else roll -= scale * (local < -12 ? .043 : .095) * (outward - desired);
                    if (outward > budget && remaining < .7) { requested = Math.Min(requested, .23); reason = "outward stopping reserve"; }
                    else if ((settled || hybrid || (ready && near)) && ready && speed < p.Peak && c.Aperture > .075)
                    { requested = Math.Max(requested, p.Drive); reason = "acceleration corridor"; }
                    else if (local >= -9 && local <= 21 && ready && c.Aperture > .13 && remaining > .45 && speed < p.Peak - 5)
                    { requested = Math.Max(requested, .54 * p.Drive); reason = "controlled alignment overlap"; }
                }
                else if (toEntry >= -14 && preparing)
                {
                    if (p.Technique == "C") { requested *= Smooth37((toEntry + 8) / 10); reason = "natural coast at turn-in"; }
                    if (p.Technique == "C" && toEntry is >= -5 and < 20) requested = 0;
                    if (p.Technique is "B" or "D" or "E" && c.FrontLoad >= 240 && c.Aperture > .09 && speed < p.Peak)
                    { requested = Math.Max(requested, p.Technique == "B" ? .22 : .32); reason = "powered preparation"; }
                }
                else if (p.ExitBoost > 0 && toEntry < -lab.Bend.Length + 18 && c.FrontLoad > 255 &&
                         Math.Abs(c.RollRate) < .85 && Math.Abs(c.Slip) < .32 && c.Aperture > .055)
                { requested = Math.Clamp(requested + p.ExitBoost, 0, 1); reason = "loaded exit drive reapplication"; }
                if (speedContinuation && c.Rescue == 0 && local >= 0 && local < p.Settle && gap > 1.15 &&
                    c.Aperture > .056 && c.FrontLoad > 120 && Math.Abs(c.RollRate) < 1.45 && Math.Abs(angle) < .13 && speed < p.Peak)
                { requested = Math.Max(requested, p.Drive); reason = "loaded continuation acceleration floor"; }
                string phase = preparing ? "turn-in/recovery" : settled ? "outside acceleration" : "alignment";
                logs.Add(new(c.State.Time, c.Station, phase, reason, requested, incoming.Drive, speed, gap, outward,
                    c.FrontLoad, incoming.SpeedTargetKph));
                return incoming with { Drive = (float)requested, Roll = Math.Clamp(roll, c.Floor, .43),
                    Rider = BoundRider230(incoming.Rider + new Vec215(.022 * Math.Max(0, requested - incoming.Drive), 0, 0)) };
            }
        }

        static Tape48 LoadTape(string path) => Read199<JsonElement>(path).GetProperty("Tape").Deserialize<Tape48>(Json)!;
    }

    private static Window48 Shift231(Window48 w, int n) => w with { Exit = w.Exit + n * Half44,
        Entry = w.Entry + n * Half44, Apex = w.Apex + n * Half44, NextExit = w.NextExit + n * Half44,
        Finish = w.Finish + n * Half44 };

    private static double Outward231(State215 s, Geometry215 g, double heading) =>
        (s.Momentum.X * Math.Sin(heading) - s.Momentum.Y * Math.Cos(heading)) / g.Base.Mass;
}
