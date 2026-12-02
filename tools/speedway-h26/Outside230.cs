using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Plan230(string Id, string Technique, double? Fraction, double MoveOutMeters,
        double SettleMeters, double TurnInMeters, double EntryDrop, double ApexDelta, double ApexFraction,
        double ExitDelta, double Preview, double Damping, float ApproachDrive, double DriveTo,
        double PeakRequest, double LoadGate, double ForeAft, double Lateral, bool Legacy = false, bool SettledExit = false,
        double CornerBlend = 1, bool AnchorGuide = false);

    private sealed record Trial230(Plan230? Plan, string Id, Checkpoint38 Root, Checkpoint38 Fork, Metrics48 Metrics,
        Metrics48? Following, Summary230 Telemetry, double ControllerCpu, double IntegrationCpu,
        bool ControllerRefusal, object? Rejected);

    private static void Outside230(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        var g = lab.Geometry(true);
        var original = Original229(lab, "recovery", "recovery-21");
        var turn = Original229(lab, "turn-in", "turn-120-08");
        var window = original.Trial.Window;
        var basis = Guides46(lab).Single(p => p.Name == "H44-A225").Route;
        var envelope = ReadPlain214<Envelope48>(Source46(lab, 228, "force-envelope.json"));
        var verb = arguments.FirstOrDefault();
        if (verb == "audit")
        {
            var plans = arguments.Skip(1).Select(path => Read199<JsonElement>(path).GetProperty("Result")
                .GetProperty("Plan").Deserialize<Plan230>(Json)!).ToArray();
            Screen(plans, repeat: false, auditDrive: true);
        }
        else if (verb == "repeat")
        {
            var seeds = arguments.Skip(1).SelectMany(path => ReadPlain214<Trial230[]>(path))
                .Where(p => p.Plan is not null && p.Metrics.Completed && p.Plan.Technique != "Anchor control")
                .OrderBy(t => t.Metrics.Seconds).GroupBy(t => (t.Plan!.Technique, t.Plan.Fraction))
                .Select(p => p.First().Plan!).Take(4).ToArray();
            Screen(seeds.Select(p => p with { Id = "repeat-" + p.Id }).ToArray(), repeat: true);
        }
        else if (verb == "refine")
        {
            var candidates = OutsidePlans230().Select((p, index) =>
            {
                int variant = index % 3;
                return p with
                {
                    Id = "settled-" + p.Id, SettledExit = true, MoveOutMeters = -new[] { 4d, 7, 10 }[variant],
                    SettleMeters = new[] { 23d, 27, 30 }[variant], TurnInMeters = Math.Min(31 - 3 * variant, p.TurnInMeters),
                    ApproachDrive = new[] { .27f, .52f, .78f }[variant], DriveTo = 13 + variant * 6,
                    ForeAft = .010 + .012 * variant, Damping = 3.6 + variant * 1.4,
                    CornerBlend = new[] { .48, .72, 1 }[variant], Legacy = variant < 2
                };
            }).ToArray();
            Screen(candidates, repeat: false);
        }
        else if (verb == "anchor")
        {
            var proposals = OutsidePlans230().Select((p, index) =>
            {
                int variant = index % 3;
                return p with { Id = "anchored-" + p.Id, AnchorGuide = true, ApproachDrive = new[] { 0f, .42f, .82f }[variant],
                    DriveTo = 19 + 3 * variant, SettleMeters = 27 + 3 * variant, PeakRequest = 112 + 4 * variant,
                    TurnInMeters = Math.Clamp(p.TurnInMeters, 16, 29), CornerBlend = .25 + .22 * variant,
                    LoadGate = 145 + 35 * variant };
            }).ToArray();
            Screen([proposals[0] with { Id = "anchor-live-control", Technique = "Anchor control", ApproachDrive = 0 }, .. proposals],
                repeat: false);
        }
        else if (verb == "focus")
        {
            var seed = ReadPlain214<Trial230[]>(arguments[1]).Where(p => p.Plan is not null && p.Metrics.Completed)
                .MinBy(p => p.Metrics.Seconds)?.Plan ?? throw new InvalidOperationException("A completed outside guide is required.");
            var widths = new[] { .75, .775, .80, .825, .85, .875, .90, .925 };
            var proposals = (from width in widths from variant in Enumerable.Range(0, 7) select seed with
            {
                Id = FormattableString.Invariant($"focused-{width * 1000:000}-{variant}"), Fraction = width,
                TurnInMeters = Math.Clamp(seed.TurnInMeters + (variant - 2) * 2.5, 16, 33),
                EntryDrop = Math.Max(.15, seed.EntryDrop + (variant - 2) * .17),
                CornerBlend = Math.Clamp(seed.CornerBlend + .07 * (variant - 3), .25, .75),
                ApproachDrive = Math.Clamp(seed.ApproachDrive + .035f * (variant - 1), .16f, .52f),
                DriveTo = seed.DriveTo + (variant - 2) * 1.6,
                ApexDelta = seed.ApexDelta - .16 * (variant - 3)
            }).ToArray();
            Screen(proposals, repeat: false);
        }
        else if (verb == "isolate")
        {
            var seed = ReadPlain214<Trial230[]>(arguments[1]).Where(p => p.Plan is not null && p.Metrics.Completed)
                .MinBy(p => p.Metrics.Seconds)?.Plan ?? throw new InvalidOperationException("A completed outside guide is required.");
            double?[] widths = [.75, .765, .78, .795, .81, .825, .84, .85, .875, .90, .925, .95, null];
            var width = widths.Select((fraction, i) => seed with { Id = $"isolated-width-{i:00}", Fraction = fraction });
            var turnIn = new[] { -5d, -3, -1.5, 1.5, 3, 5, 7, 9 }.Select((shift, i) => seed with
                { Id = $"isolated-turn-{i:00}", TurnInMeters = Math.Clamp(seed.TurnInMeters + shift, 14, 36) });
            var power = new[] { .18f, .22f, .25f, .29f, .32f, .35f, .39f, .42f }.Select((drive, i) => seed with
                { Id = $"isolated-drive-{i:00}", ApproachDrive = drive });
            Screen(width.Concat(turnIn).Concat(power).ToArray(), repeat: false);
        }
        else if (verb == "screen") Screen(OutsidePlans230(), repeat: false);
        else throw new ArgumentException("Use screen, refine, anchor, focus <screen.json>, isolate <screen.json> or repeat <screen.json> ...");

        void Screen(Plan230[] proposals, bool repeat, bool auditDrive = false)
        {
            var control = Replay48(lab, g, original.Tape, schedule: true);
            var flight = control.Motion.Flight;
            Checkpoint38 root = original.Tape.Seed;
            var review = Reviews48(control, original.Tape.Clock).ToArray();
            var minima = PrefixMinima48(lab, g, flight, 0);
            double[] offsets = flight.Steps.Select(r => lab.Course.Mark(r.After, g).Road.OffsetMeters).ToArray();
            int turnReview = review.Single(i => flight.Steps[i].After == turn.Tape.Seed.State);
            double recoveryAt = flight.Distances[review.MinBy(i => Math.Abs(flight.Distances[i] - (window.Entry + 40)))];
            var repeatWindow = window with { Exit = window.NextExit, Entry = window.Entry + Half44,
                Apex = window.Apex + Half44, NextExit = window.NextExit + Half44, Finish = window.Finish + Half44 };
            double finish = repeat ? repeatWindow.Finish : window.Finish;
            var comparison = OutsideReceipt230(lab, g, "recovery-21", null, root, root, window,
                null, original.Tape.Clock, control, output);

            var rows = proposals.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(p =>
            {
                int cut = p.AnchorGuide ? turnReview : review.Last(i => flight.Distances[i] < window.Exit - p.MoveOutMeters);
                var start = AtReview48(control, original.Tape.Clock, cut);
                var clock = End229(start.Clock, start.Seed.State.Time + (repeat ? 28 : 17), finish);
                var guide = original.Trial.Plan.Guide with { Line = null, Preview = p.Preview, Damping = p.Damping };
                var policy = !p.AnchorGuide ? original.Trial.Plan with { Id = p.Id, Guide = guide,
                    Mode = p.Legacy ? Guidance48.Legacy : Guidance48.Force, PeakDemand = p.PeakRequest,
                    EntryLead = p.TurnInMeters + 10, ForceFraction = .92, Forward = p.ForeAft,
                    Lateral = p.Lateral, ExitTarget = 89, ExitLead = 21 } : turn.Trial.Plan with { Id = p.Id };
                double baseOffset(double station) => offsets[Index43(flight.Distances, station)];
                bool zero = p.Technique == "Anchor control";
                var audits = new List<DriveReview48>();
                var caps = new List<object>();
                var suffix = Run48(lab, g, basis, start with { Clock = clock }, policy, envelope, finish,
                    periodic: p.AnchorGuide ? Recovery : null, intervention: zero ? null : Drive, outsideLine: zero ? null : Line,
                    driveAudit: auditDrive ? audits.Add : null);
                if (auditDrive) Save(Path.Combine(output, p.Id + ".drive-audit.json"), new { p, Reviews = audits, OutsideCaps = caps });
                var prefixMargin = (Math.Min(minima[cut].Boundary, H36Footprint.Clearance(lab.Track, g, root.State)),
                    Math.Min(minima[cut].Ground, H36Footprint.GroundMargin(g, root.State)));
                var combined = Join48(control, suffix, root, 0, cut + 1, prefixMargin);
                return OutsideReceipt230(lab, g, p.Id, p, root, start.Seed, window,
                    repeat ? repeatWindow : null, clock, combined, output);

                Plan48 Recovery(Checkpoint38 at, Forces215? forces)
                {
                    double phase = at.Distance - window.Entry;
                    phase -= Half44 * Math.Floor(phase / Half44);
                    double offset = recoveryAt - window.Entry;
                    if (phase < offset || phase >= lab.Bend.Length + 24) return turn.Trial.Plan;
                    if (zero || phase >= offset + 5 || (forces is not null && forces.Front.Normal > 385 &&
                        Math.Abs(RollRate36(at.State, g.Motion(at.State).BodyRate)) < .85)) return original.Trial.Plan;
                    return turn.Trial.Plan;
                }

                Func<double, double> Line(Checkpoint38 at, Plan48 selected)
                {
                    var state = at.State;
                    var road = lab.Course.Mark(state, g).Road;
                    double extent = OutwardExtent230(g, state, road.Heading);
                    double roll = Math.Abs(g.Motion(state).BodyRate.X);
                    double headingError = Math.Abs(Difference38(Heading38(state), road.Heading));
                    double allowance = .095 + Math.Min(.15, .12 * roll + .22 * headingError);
                    double halfSpan = p.Fraction is null ? Math.Max(.28, extent) : Math.Max(.40, extent);
                    double widest = Frame.PhysicalWidthMeters(Frame.RoadAt(lab.Bend.Entry + window.Entry - 10, 0));
                    if (p.SettledExit)
                    {
                        double outward = Math.Max(0, -Math.Sin(Difference38(Heading38(state), road.Heading)) * Speed38(state, g) / 3.6);
                        allowance += Math.Min(.65, ReactionSeconds216 * outward + outward * outward / 9);
                    }
                    double outside = Math.Min((p.Fraction ?? 1) * widest - 1,
                        widest - 1 - halfSpan - SpatialBike36.RequiredSweptMeters - allowance);

                    if (p.AnchorGuide)
                    {
                        var active = selected.Guide;
                        return reference =>
                        {
                            double station = reference - lab.Bend.Entry;
                            double natural = active.Line is { } family ? Lane48(lab, basis, active, family, reference)
                                : Lane44(lab, basis.Route, reference);
                            double d = station - window.Exit;
                            double cycle = d - Half44 * Math.Floor(d / Half44);
                            double straight = window.Entry - window.Exit;
                            if (cycle < straight)
                            {
                                double onset = p.SettleMeters - 13;
                                double entry = straight - p.TurnInMeters;
                                double bump = Smooth37((cycle - onset) / 13) * (1 - Smooth37((cycle - entry) / (straight - entry)));
                                return natural + p.CornerBlend * bump * (outside - natural);
                            }
                            if (cycle < straight + 44)
                            {
                                double inside = cycle - straight;
                                double bend = Smooth37(inside / 16) * (1 - Smooth37((inside - 25) / 19));
                                return natural + .27 * p.CornerBlend * bend * p.ApexDelta;
                            }
                            return natural;
                        };
                    }

                    return reference =>
                    {
                        double station = reference - lab.Bend.Entry;
                        double shift = Half44 * Math.Floor((station - window.Entry) / Half44);
                        double phase = station - window.Entry - shift;
                        if (station < window.Entry - p.TurnInMeters && station < window.Exit + p.SettleMeters)
                        {
                            double blend = (station - start.Seed.Distance + 4) /
                                (window.Exit + p.SettleMeters - start.Seed.Distance + 4);
                            return Lerp44(baseOffset(station), outside, blend);
                        }
                        double alpha = p.ApexFraction * lab.Bend.Length;
                        double entry = outside - p.EntryDrop;
                        double apex = Math.Clamp(outside + p.ApexDelta, 5, 14);
                        double exit = Math.Clamp(outside + p.ExitDelta, 6.5, 11.6);
                        if (phase < lab.Bend.Length)
                        {
                            double proposed = phase < alpha ? Lerp44(entry, apex, phase / alpha) :
                                Lerp44(apex, exit, (phase - alpha) / (lab.Bend.Length - alpha));
                            if (!p.SettledExit || station >= window.NextExit) return proposed;
                            double mix = 1 - (1 - p.CornerBlend) * Smooth37(phase / 19) *
                                (1 - Smooth37((phase - lab.Bend.Length + 16) / 16));
                            return baseOffset(station) + mix * (proposed - baseOffset(station));
                        }
                        if (phase < lab.Bend.Length + 12 && station >= window.Entry)
                            return Lerp44(exit, outside, (phase - lab.Bend.Length) / 12);
                        if (phase < Half44 - p.TurnInMeters) return outside;
                        return Lerp44(outside, entry, (phase - Half44 + p.TurnInMeters) / p.TurnInMeters);
                    };
                }

                RollReference36 Drive(ReferenceContext44 c, RollReference36 current)
                {
                    double straight = window.Entry - window.Exit;
                    double d = c.Station - window.Exit;
                    double cycle = d - Half44 * Math.Floor(d / Half44);
                    if (d < -6 || c.Rescue > 0) return current;
                    double velocity = Math.Abs(Difference38(Heading38(c.State), c.Body.Road.Heading));
                    bool ready = c.FrontLoad >= p.LoadGate && velocity < .105 && Math.Abs(c.RollRate) < 1.15 && c.Aperture > .075;
                    if (cycle < p.DriveTo && p.PeakRequest > c.Body.Speed * 3.6 && ready)
                        current = current with { Drive = Math.Max(current.Drive, p.ApproachDrive) };
                    if (p.AnchorGuide) return current;
                    if (p.SettledExit && cycle < straight - 5)
                    {
                        double gap = Frame.PhysicalWidthMeters(c.Body.Road) - 1 - c.Body.Road.OffsetMeters;
                        double outward = -Math.Sin(Difference38(Heading38(c.State), c.Body.Road.Heading)) * c.Body.Speed;
                        if (outward > .20 && gap - outward * .28 < 1.15)
                        {
                            if (auditDrive) caps.Add(new { c.State.Time, c.Station, c.Rescue, Gap = gap, Outward = outward,
                                PriorDrive = current.Drive, Ceiling = .24 });
                            current = current with { Drive = Math.Min(current.Drive, .24f),
                                Roll = Math.Clamp(Math.Min(current.Roll, -.15 - .17 * outward), c.Floor, .43) };
                        }
                    }
                    double toTurn = straight - cycle;
                    if (toTurn > p.TurnInMeters || toTurn < -22) return current;
                    var shift = new Vec215(p.ForeAft, p.Lateral, -.004) * Smooth37((p.TurnInMeters - toTurn) / 12);
                    return current with
                    {
                        Rider = BoundRider230(current.Rider + shift),
                        Roll = Math.Clamp(current.Roll - .065 * c.RollRate * (1 - Smooth37(c.Aperture / .14)), c.Floor, .43)
                    };
                }
            }).ToArray();
            Save(Path.Combine(output, "screen.json"), rows.Prepend(comparison).ToArray());
        }
    }

    private static Vec215 BoundRider230(Vec215 r) => new(
        Math.Clamp(r.X, -Command215.MaximumForwardTarget, Command215.MaximumForwardTarget),
        Math.Clamp(r.Y, -Command215.MaximumLateralTarget, Command215.MaximumLateralTarget),
        Math.Clamp(r.Z, -Command215.MaximumVerticalTarget, Command215.MaximumVerticalTarget));

    private static double OutwardExtent230(Geometry215 g, State215 s, double heading)
    {
        var normal = new Vec215(Math.Sin(heading), -Math.Cos(heading), 0);
        return H36Footprint.Parts(g, s).Max(part => part.Radius +
            Math.Max((part.A - s.Center).Dot(normal), (part.B - s.Center).Dot(normal)));
    }

    private static Plan230[] OutsidePlans230()
    {
        var width = new double?[] { .75, .85, .90, .95, null };
        var techniques = new[] { "A-early", "B-progressive", "C-radius", "D-inward-apex", "E-free-line" };
        return (from lane in width.Select((f, index) => (f, index)) from family in Enumerable.Range(0, 5)
            from i in Enumerable.Range(0, 3) select Build(lane.f, lane.index, family, i)).ToArray();

        Plan230 Build(double? fraction, int lane, int family, int variant)
        {
            double q = Radical47(3 * lane + variant + 1, 3);
            double lead = new[] { 39d, 25, 30, 21, 19 + 21 * q }[family] + (variant - 1) * 4;
            double entry = new[] { 1.20, .58, .26, .46, .10 + 1.3 * q }[family];
            double apex = new[] { -.35, -.85, 2.35, -2.80, -1.9 + 3.9 * q }[family];
            double cornerExit = new[] { -.90, -.45, .05, -.15, -.90 + 1.6 * q }[family];
            return new(FormattableString.Invariant($"{techniques[family]}-{(fraction.HasValue ? ((int)Math.Round(fraction.Value * 100)).ToString() : "max")}-{variant}"),
                techniques[family], fraction, 30 + 6 * (2 - variant), 3 + (variant - 1) * 5, lead, entry, apex, .47 + .13 * q,
                cornerExit, 1.2 + (variant - 1) * 2, 1.75 + 1.4 * variant, new[] { .40f, .72f, .92f }[variant],
                new[] { 12d, 21, 31 }[variant], new[] { 102d, 112, 120 }[variant], 155 + 40 * variant,
                .020 + .018 * variant, -.017 + .017 * variant, Legacy: variant == 0);
        }
    }
}
