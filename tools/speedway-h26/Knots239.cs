using System.Text.Json;
using StateR = SpeedwayHandling.ReducedPlant236.State;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record Knot239(double Drive, double Steer, Vec215 Rider, double Foot);
    private sealed record SlidePlan239(string Id, Knot239[] Controls, string? Parent, int ForkSlot);
    private sealed record SlideTrial239(SlidePlan239 Plan, ReducedRun236 Run, string CommandDigest, double Heading,
        double PaidSlide, double MinimumDelayReserve, double RollReserve, double RollRate, double Viability);

    private static void References239(Lab38 lab, string output)
    {
        References238(lab, output);
        var g = Carrier234(lab);
        var special = new[] { ("R2-boot", "held-curve", "S12-R3"), ("R2-boot", "slide-initiation", "S36-R7"),
            ("pitch-heave", "slide-initiation", "S36-R7"), ("pitch-heave", "established-powered-slide", "S57-R2") };
        foreach (var (variant, root, id) in special)
        {
            var old = Read199<JsonElement>(Source46(lab, 238, $"sliding/{variant}/{root}.json.gz"));
            var trials = old.GetProperty("Trials").Deserialize<SlideRow238[]>(Json)!;
            var expected = trials.Single(r => r.Plan.Id == id);
            var input = Case238(lab, root);
            var start = Start238(input);
            double until = start.Seed.State.Time + 2;
            var tape = ArchivedCommands239(start, input, until, expected.Plan, trials.ToDictionary(x => x.Plan.Id));
            var selected = Plants239.Single(x => x.Id == variant);
            var rModel = Plant238(lab, g, selected);
            var initial = rModel.Map(g, start.Seed.State, input.Last);
            var legacy = RunReduced236(lab, rModel, initial, start.Seed.Distance, tape, .01, until, null);
            if (legacy.Digest != expected.Digest || legacy.Stop != expected.Stop) throw new InvalidDataException(id);
            var referenceGeometry = Plant238(lab, g, selected with { SharedGeometry = false });
            var separate = RunReduced236(lab, referenceGeometry, initial, start.Seed.Distance, tape, .01, until, null);
            if (!legacy.Motion.SequenceEqual(separate.Motion) || legacy.Digest != separate.Digest ||
                legacy.MinimumGround != separate.MinimumGround || legacy.MinimumBoundary != separate.MinimumBoundary)
                throw new InvalidDataException("Shared geometry changed the matched tape.");
            var exactClock = End229(start.Clock, until);
            var c = Shoot236(lab, g, start, exactClock, id, tape);
            var canonical = Capture229(lab, g, id, exactClock, c);
            var proof = Digest46(lab, g, canonical.Clock, Replay48(lab, g, canonical));
            if (!SameMotion46(canonical.Expected, proof) || canonical.Expected.Ground != proof.Ground ||
                canonical.Expected.Boundary != proof.Boundary) throw new InvalidDataException("Matched exact-C replay drift.");
            var rFull = RunReduced236(lab, Plant238(lab, g, selected with { GroundSweep239 = true }), initial,
                start.Seed.Distance, tape, .01, until, null, posture239: true);
            var accepted = c.Motion.Flight;
            var rAt = rFull.Motion.TakeWhile(x => x.Time <= Math.Min(accepted.Final.State.Time, rFull.End.Time) + 1e-8).ToArray();
            var causal = new[] { .02, .05, .10, .20, .30, .50, .75, 1, 1.5, 2 }.Select(delta =>
            {
                double time = initial.Time + delta;
                var exact = accepted.Steps.LastOrDefault(x => x.After.Time <= time + 1e-8);
                var reduced = rAt.LastOrDefault(x => x.Time <= time + 1e-8);
                return new { Delta = delta, C = exact is null ? null : new { exact.After, exact.Forces.Front, exact.Forces.Rear,
                    Boot = exact.Forces.LeftFoot, Rate = g.Motion(exact.After), exact.Forces.Drag }, R = reduced };
            });
            Save(Path.Combine(output, $"{variant}-{root}-{id}.json.gz"), new { Id = id, Variant = selected, Root = root,
                Commands = tape, R = new { legacy.Initial, legacy.End, legacy.Stop, legacy.Digest, Expected = expected.Digest,
                    Separate = separate.Digest, legacy.MinimumBoundary, legacy.MinimumGround, Full = rFull }, Exact = canonical,
                Replay = proof, Compare = causal }, true);
        }
    }

    private static Activation215[] ArchivedCommands239(Start47 start, Mechanical237 input, double until,
        Knots238 plan, Dictionary<string, SlideRow238> trials)
    {
        var tape = Make238(start, input.Tape.Tape, until, plan);
        if (plan.Parent is { } parent && plan.ReplanAt is { } review)
            tape = Make238(start, input.Tape.Tape, until, trials[parent].Plan)
                .TakeWhile(q => q.Requested < review - 1e-10)
                .Concat(tape.Where(q => q.Requested >= review - 1e-10)).ToArray();
        return tape;
    }

    private static void KnotsSearch239(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var variant = Plants239.Single(v => v.Id == "coupled-three-axis") with { GroundSweep239 = true };
        var model = Plant238(lab, g, variant);
        const double mesh = .01, duration = 2.4;
        double[] times = [0, .30, .60, .90, 1.26, 1.68, 2.4];
        foreach (var id in new[] { "established-powered-slide", "slide-initiation", "held-curve", "held-boot-load" })
        {
            var input = Case238(lab, id);
            var at = Start238(input);
            var s0 = model.Map(g, at.Seed.State, input.Last);
            double until = s0.Time + duration;
            var histories = Enumerable.Range(0, 60).Select(i =>
            {
                double U(int radix, int knot) => Radical47(i + 1 + knot * 61, radix);
                var controls = times.Select((seconds, k) =>
                {
                    var anchored = input.Tape.Tape.LastOrDefault(x => x.Requested <= s0.Time + seconds + 1e-9);
                    var command = anchored == default ? s0.Active : anchored.Command;
                    double gas = i < 12 ? new[] { .35, .76, 1.0 }[i % 3] : Math.Clamp((k < 2 ? .14 : k < 5 ? .25 : .42) +
                        .64 * U(3, k), 0, 1);
                    double steer = command.Bike.SteeringRadians + .13 * (U(5, k) - .5);
                    return new Knot239(gas, steer, command.Target + new Vec215(U(7, k)-.5, U(11, k)-.5, U(13, k)-.6) * .145,
                        Math.Clamp(command.LeftFoot + .66 * (U(17, k) - .42), 0, 1));
                }).ToArray();
                return new SlidePlan239($"K{i:00}", controls, null, 0);
            }).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(plan => Evaluate(plan, null)).ToArray();
            var parents = histories.Where(x => x.Run.End.Time - s0.Time >= .70)
                .GroupBy(x => (Math.Sign(x.Run.End.Roll), Math.Sign(x.Run.End.RollRate),
                    (int)(x.PaidSlide / .3), (int)(x.Run.End.Velocity.Norm / 3)))
                .Select(gr => gr.MaxBy(x => x.Viability)!)
                .OrderByDescending(x => x.Viability).Take(5).ToArray();
            var children = parents.SelectMany(p => Enumerable.Range(0, 9).Select(i => (Parent: p, Index: i)))
                .AsParallel().AsOrdered().WithDegreeOfParallelism(5)
                .Select(task =>
                {
                    var p = task.Parent;
                    int i = task.Index;
                    var changed = p.Plan.Controls.Select((k, n) => n < 2 ? k : k with
                    {
                        Drive = Math.Clamp(k.Drive + .65 * (Radical47(i + n * 11 + 1, 3) - .5), 0, 1),
                        Steer = k.Steer + .14 * (Radical47(i + n * 11 + 1, 7) - .5),
                        Rider = k.Rider + new Vec215(Radical47(i+n+1, 11)-.5, Radical47(i+n+1, 13)-.5,
                            Radical47(i+n+1, 17)-.5) * .115,
                        Foot = Math.Clamp(k.Foot + .5 * (Radical47(i+n+1, 19)-.5), 0, 1)
                    }).ToArray();
                    return Evaluate(new($"{p.Plan.Id}-R{i}", changed, p.Plan.Id, 9), p);
                }).ToArray();
            var unique = histories.Concat(children).DistinctBy(x => x.CommandDigest).ToArray();
            var top = unique.OrderByDescending(x => x.Viability).Take(3)
                .Concat(unique.Where(x => x.Plan.Controls.Select(k => k.Drive).Distinct().Count() == 1)
                    .OrderByDescending(x => x.Viability).Take(2))
                .Concat(unique.OrderByDescending(x => x.PaidSlide).Take(2)).DistinctBy(x => x.CommandDigest).ToArray();
            foreach (var item in top)
            {
                var run = item.Run;
                CheckReduced238(lab, model, run, at.Seed.Distance, mesh, until, null);
                Save(Path.Combine(output, $"{id}-{item.Plan.Id}.json.gz"), new { item.Plan,
                    Receipt = new Receipt239(variant, id, at.Seed, s0, at.Seed.Distance, null, mesh, until, null,
                        run.Commands, run.Digest, run.Stop, run.Station, run.MinimumBoundary, run.MinimumGround),
                    run.Motion, run.End, run.Energy, item.Heading, item.PaidSlide, item.Viability,
                    item.RollReserve, item.RollRate, item.MinimumDelayReserve, CommandOnly = true }, true);
            }
            Save(Path.Combine(output, $"knots-{id}.json"), new { Id = id, Variant = variant, Times = times,
                Source = at.Seed, Initial = s0, Parents = parents.Select(x => x.Plan.Id), Unique = unique.Length,
                Trials = unique.Select(x => new { x.Plan, x.CommandDigest, x.Run.Digest, x.Run.Stop, x.Run.Station,
                    Accepted = x.Run.End.Time - s0.Time, x.Run.MinimumBoundary, x.Run.MinimumGround, x.PaidSlide, x.Heading,
                    x.MinimumDelayReserve, x.RollRate, x.RollReserve, x.Viability }) });
            Console.WriteLine($"{id}: {unique.Length} distinct controls, {parents.Length} parents, {unique.Count(x => x.Run.End.Time >= until - 1e-8)} horizons");

            SlideTrial239 Evaluate(SlidePlan239 plan, SlideTrial239? parent)
            {
                var queue = new List<Activation215>(at.Queue);
                for (int i = 0; s0.Time + i * Cadence38 <= until + 1e-9; i++)
                {
                    double elapsed = i * Cadence38, now = s0.Time + elapsed;
                    if (parent is not null && i < plan.ForkSlot)
                    {
                        queue.Add(parent.Run.Commands.Single(x => x.Requested == now));
                        continue;
                    }
                    int k = Math.Max(0, Array.FindLastIndex(times, x => x <= elapsed));
                    int next = Math.Min(k + 1, times.Length - 1);
                    double w = next == k ? 0 : Smooth37((elapsed - times[k]) / (times[next] - times[k]));
                    var a = plan.Controls[k];
                    var b = plan.Controls[next];
                    queue.Add(new(now, now + ReactionSeconds216, Command238(a.Steer + w * (b.Steer - a.Steer),
                        a.Drive + w * (b.Drive - a.Drive), a.Rider + (b.Rider - a.Rider) * w, a.Foot + w * (b.Foot - a.Foot))));
                }
                var run = RunReduced236(lab, model, s0, at.Seed.Distance, queue.ToArray(), mesh, until, null, posture239: true);
                if (parent is not null)
                {
                    double lockUntil = s0.Time + plan.ForkSlot * Cadence38 + ReactionSeconds216;
                    if (!run.Motion.Where(x => x.Time <= lockUntil + 1e-9).SequenceEqual(
                            parent.Run.Motion.Where(x => x.Time <= lockUntil + 1e-9)))
                        throw new InvalidDataException("The optimized suffix disturbed the irrevocable prefix.");
                }
                var tail = run.Motion.LastOrDefault();
                double turn = run.Motion.Length == 0 ? 0 : Difference38(tail.Direction, Math.Atan2(s0.Velocity.Y, s0.Velocity.X));
                double slide = run.Motion.Where(x => x.Drive >= .30 && Math.Abs(Difference38(x.Direction, x.Heading)) >= .07 &&
                    x.Curvature * Math.Pow(x.Kph / 3.6, 2) >= .5).Sum(x => x.Step);
                double delay = run.Motion.Length == 0 ? -1 : tail.SweptOuter - .50 -
                    ReactionSeconds216 * (Math.Max(0, tail.Outward) + .55 * Math.Abs(tail.RollRate));
                double rollReserve = (tail.Attitude239?.Ground ?? 0) - .35 * ReactionSeconds216 * Math.Abs(run.End.RollRate);
                double viability = .80 * (run.End.Time - s0.Time) + Math.Clamp(turn, -.65, 1.5) +
                    .30 * slide + .30 * Math.Clamp(delay, -2, 1) + 7 * rollReserve - .13 * Math.Abs(run.End.RollRate);
                return new(plan, run, Hash46(queue.Skip(at.Queue.Length)), turn, slide, delay, rollReserve, run.End.RollRate, viability);
            }
        }
    }
}
