using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record ReactionReview237(Checkpoint38 Start, Activation215[] Pending, double Kph,
        double OutwardMetersPerSecond, double OuterFootprintMeters, double RollRadians, double RollRateRadiansPerSecond,
        double? FrontNormalNewtons, double? RearSlip, double EarliestActivation, bool ReachedActivation,
        int MatchingArchivedSteps, RunDigest46 Receipt, RejectedStep45? Rejected);

    private static void ReactionFront237(Lab38 lab, string output)
    {
        const string archivedStudy = "4fc98293384b7bc123d2653d2c9f70baf835bbe3";
        const double preExitMeters = 12;
        var plant = Carrier234(lab);
        var first = Original229(lab, "recovery", "recovery-21").Trial.Window;
        string archive = Path.Combine(lab.Root, "data", "experiments", "speedway237");
        var cases = new[]
        {
            ("B-root-2-08", Source237(lab, "exact/B-root/B-root-2-08.json.gz"), true),
            ("C-30", Path.Combine(archive, "exit/C/C-30.json.gz"), false),
            ("D-54", Path.Combine(archive, "exit/D/D-54.json.gz"), false),
            ("A-0", Path.Combine(archive, "exit/refine/A-0.json.gz"), false),
            ("settled-27", Path.Combine(archive, "settled/settled-27.json.gz"), false)
        };

        var evidence = cases.AsParallel().AsOrdered().WithDegreeOfParallelism(cases.Length).Select(item =>
        {
            var (name, file, extend) = item;
            var tape = Tape234(file);
            var original = Replay48(lab, plant, tape);
            var replayed = Digest46(lab, plant, tape.Clock, original);
            if (tape.Expected.Boundary != replayed.Boundary || tape.Expected.Ground != replayed.Ground)
                throw new InvalidDataException($"Archived clearance differs on {name}.");
            var clock = extend ? End229(tape.Clock, replayed.End.State.Time + 2 * ReactionSeconds216) : tape.Clock;
            var track = extend ? Replay48(lab, plant, tape with { Clock = clock }, enforce: false) : original;
            var flight = track.Motion.Flight;
            if (extend && !flight.Steps.Take(original.Motion.Flight.Steps.Length).Select(row => row.After)
                    .SequenceEqual(original.Motion.Flight.Steps.Select(row => row.After)))
                throw new InvalidDataException("Extending the original exit marker changed its reached state history.");

            var reviews = Reviews48(track, clock)
                .Where(i => flight.Distances[i] >= first.NextExit - preExitMeters)
                .Where(i => clock.FinishMeters is not { } finish || flight.Final.Distance < finish ||
                    flight.Steps[i].After.Time + ReactionSeconds216 <= flight.Final.State.Time)
                .Select(AuditDelay).ToArray();
            if (reviews.Length == 0) throw new InvalidDataException($"No eligible reviews on {name}.");
            int blocked = Array.FindIndex(reviews, r => !r.ReachedActivation);
            Console.WriteLine($"{name}: {reviews.Length} reviews, {reviews.Count(r => !r.ReachedActivation)} pre-activation refusals");
            return new
            {
                Name = name,
                Replayed = replayed,
                TailExtendedWithoutNewRequests = extend,
                LastBeforeFirstBlock = blocked > 0 ? reviews[blocked - 1] : null,
                FirstBlocked = blocked < 0 ? null : reviews[blocked],
                Reviews = reviews
            };

            ReactionReview237 AuditDelay(int index)
            {
                var at = AtReview48(track, clock, index);
                var state = at.Seed.State;
                double activation = state.Time + ReactionSeconds216;
                // Replay the active command and irrevocable FIFO. No request from this review
                // can alter the mechanical motion strictly before its earliest activation.
                var localClock = End229(clock, activation);
                var local = Shoot236(lab, plant, at, localClock, name, at.Queue);
                var result = local.Motion.Flight;
                int compared = 0;
                foreach (var step in result.Steps)
                {
                    if (step.After.Time >= activation - ReviewTolerance46) break;
                    int recordedIndex = index + 1 + compared;
                    if (recordedIndex >= flight.Steps.Length) break;
                    var recorded = flight.Steps[recordedIndex];
                    if (step.After != recorded.After || step.Forces != recorded.Forces || step.Plan != recorded.Plan)
                        throw new InvalidDataException($"Irrevocable prefix differs on {name} at {state.Time:R}.");
                    compared++;
                }
                var road = lab.Course.Mark(state, plant).Road;
                return new(at.Seed, at.Queue.Skip(state.Next).ToArray(), Speed38(state, plant),
                    Outward231(state, plant, road.Heading), Outer231(lab, plant, state),
                    state.Pose.Roll, RollRate36(state, plant.Motion(state).BodyRate),
                    at.Last?.Front.Normal, at.Last?.RearSlip, activation, result.Final.State.Time >= activation - 1e-9,
                    compared, Digest46(lab, plant, localClock, local), local.Rejected);
            }
        }).ToArray();

        Save(Path.Combine(output, "reaction-front.json.gz"), new
        {
            ArchivedStudy = archivedStudy,
            ReactionSeconds = ReactionSeconds216,
            StartStation = first.NextExit - preExitMeters,
            NoNewRequests = true,
            Cases = evidence
        }, true);
    }
}
