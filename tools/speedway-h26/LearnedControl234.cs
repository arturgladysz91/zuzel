using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed class Policy234
    {
        private readonly Dictionary<int, Example234[]> bins;
        private readonly Dictionary<int, double[][]> fits;

        internal Policy234(Library234 library)
        {
            bins = library.Examples.GroupBy(e => Bucket234(e.Key)).ToDictionary(x => x.Key, x => x.ToArray());
            fits = library.Fits.ToDictionary(x => x.Bucket, x => x.Coefficients);
        }

        internal (Command215? Action, double Score, Technique234? Technique) Offer(Lab38 lab, double station,
            double[] x, bool fitted, Skill234 skill, Tune234 tune)
        {
            double phase = Phase234(station), key = Key234(station + .6 * skill.Anticipation);
            int bucket = Bucket234(key);
            Example234? first = null, second = null;
            double low = double.PositiveInfinity, next = double.PositiveInfinity;
            for (int i = bucket - 1; i <= bucket + 1; i++)
            {
                if (!bins.TryGetValue(i, out var examples)) continue;
                foreach (var e in examples)
                {
                    if ((e.Key >= 400) != (key >= 400)) continue;
                    double error = .65 * Math.Pow((e.Key - key) / 2.4, 2);
                    for (int k = 0; k < x.Length; k++)
                    {
                        double difference = (x[k] - e.Input[k]) / Scales234[k];
                        error += (k == 9 || k == 4 || k == 5 || k == 2 ? 1.2 : .13) * difference * difference;
                    }
                    if (error < low)
                    {
                        (second, next) = (first, low);
                        (first, low) = (e, error);
                    }
                    else if (error < next) (second, next) = (e, error);
                }
            }

            if (first is null || low > 6 * skill.Risk) return (null, low, null);
            var prior = first.Action;
            double steering = prior.Bike.SteeringRadians, drive = prior.Bike.Drive;
            Vec215 pose = prior.Target;
            if (second is { } e2 && next - low < .8)
            {
                double share = .42 * (1 - (next - low) / .8);
                steering += share * (e2.Action.Bike.SteeringRadians - steering);
                drive += share * (e2.Action.Bike.Drive - drive);
                pose += (e2.Action.Target - pose) * share;
            }
            steering += tune.RollGain * skill.Recovery * (.048 * (first.Input[4] - x[4]) + .010 * (first.Input[5] - x[5]));
            if (fitted && fits.TryGetValue(bucket, out var fit))
            {
                Span<double> response = stackalloc double[5];
                for (int j = 0; j < FitAxes234.Length; j++)
                {
                    int k = FitAxes234[j];
                    double delta = (x[k] - first.Input[k]) / Scales234[k];
                    for (int row = 0; row < response.Length; row++) response[row] += delta * fit[row][j];
                }
                steering += Math.Clamp(.70 * response[0], -.07, .07);
                drive += .70 * response[1];
                pose += new Vec215(response[2], response[3], response[4]) * .70;
            }
            if (tune.Athletic && station >= tune.StartAt)
            {
                double toEntry = Half44 - phase;
                double fromExit = phase - lab.Bend.Length;
                double outwardAim = Smooth37((fromExit + 27) / 27) * Smooth37((toEntry + 8) / 21);
                double outerBudget = Smooth37((x[18] - .65) / .68);
                double settled = 1 - Smooth37((-x[2] - .018) / .13);
                double widening = tune.Outside * outwardAim * outerBudget;
                double pre = Smooth37((tune.EarlyMeters + skill.Anticipation - toEntry) / 13) *
                    (1 - Smooth37((tune.ReleaseLead - toEntry) / 12));
                double bend = (1 - Smooth37((phase - 37) / 23)) * Smooth37((18 - toEntry) / 18 + (phase < 60 ? 1 : 0));
                var slipReserve = 1 - Smooth37((Math.Abs(x[9]) - .34) / .40);
                var loadReserve = Smooth37((x[7] - 160) / 230);
                drive += tune.DriveGain * Smooth37((fromExit + 12) / 15) *
                    Smooth37((toEntry - tune.ReleaseLead) / 10) * slipReserve * loadReserve * settled * outerBudget;
                drive *= 1 - pre * .65;
                drive += tune.SlideDrive * bend * slipReserve * loadReserve;
                drive += tune.Exit * Smooth37((fromExit + 24) / 25) * Smooth37((toEntry - 25) / 13) * slipReserve;
                steering += -.022 * widening * settled + .014 * widening * Smooth37((-x[2] - .015) / .1);
                steering += -.025 * pre + .018 * pre * Math.Clamp(-x[5], 0, 1.3);
                pose += new Vec215(tune.Forward * Math.Max(pre, bend), -.032 * pre, 0);
            }
            steering += .018 * skill.Line * (1 - Smooth37((.9 - x[18]) / .4));
            steering = x[17] + skill.Precision * (steering - x[17]);
            drive += .12 * (1 - skill.SpinControl) * Smooth37((Math.Abs(x[9]) - .24) / .36);
            return (new(new((float)Math.Clamp(steering, -Steering217.MaximumSteeringRadians, Steering217.MaximumSteeringRadians),
                (float)Math.Clamp(drive, 0, 1)), new(Math.Clamp(pose.X, -.22, .22),
                Math.Clamp(pose.Y, -.20, .20), Math.Clamp(pose.Z, -.18, .18))) { LeftFoot = prior.LeftFoot }, low, first.Technique);
        }
    }

    private sealed record Decision234(StateDecision44 Review, Technique234? Technique, double? DomainError,
        string Primary, string? Fallback, int ProbeSteps, double ProbeMilliseconds, double ProposalMilliseconds,
        long AllocatedBytes, bool IssuedLibrary);
    private sealed record Cost234(double Wall, double ControllerCpu, double PlantCpu, long AllocatedBytes,
        int Gen0, int Gen1, int Gen2, long PrimaryBytes, long ProbeBytes, long InverseBytes, long QueueBytes);
    private sealed record Live234(CanonicalRun46 Run, Decision234[] Decisions, Cost234 Cost);
    private sealed record Receipt234(string Name, string Mode, Skill234 Skill, bool Full, double End, string Stop,
        double? FourLapSeconds, LapReceipt44[] Laps, Cost234 Cost, JsonTiming234 Timing, int Library,
        int OutsideDomain, int InvalidPrimary, int Fallback, int ProbeSteps, RunDigest46 Digest, bool Exact);
    private sealed record JsonTiming234(int Reviews, double P50, double P95, double P99, double Max, int Missed50);

    private static JsonTiming234 Timing234(StateDecision44[] reviews)
    {
        var times = reviews.Select(x => x.Milliseconds).Order().ToArray();
        double At(double f) => times.Length == 0 ? 0 : times[(int)Math.Ceiling(times.Length * f) - 1];
        return new(times.Length, At(.5), At(.95), At(.99), At(1), times.Count(x => x > 50));
    }

    private static Route44 Route234(Plan45 baseline, Proposal47 guide, double station)
    {
        var setup = baseline.Route with { PreviewMeters = baseline.Route.PreviewMeters + guide.Preview,
            Damping = baseline.Route.Damping + guide.Damping, LeadMeters = baseline.Route.LeadMeters + guide.Lead };
        if (guide.Opening is not { } opening) return setup;
        double b = Smooth37((station - opening.Handoff) / 14);
        return b >= 1 ? setup : setup with
        {
            StraightKph = opening.PeakKph + b * (setup.StraightKph - opening.PeakKph),
            TurnAcceleration = opening.TurnAcceleration + b * (setup.TurnAcceleration - opening.TurnAcceleration),
            LeanScale = opening.LeanScale + b * (setup.LeanScale - opening.LeanScale),
            LeadMeters = opening.Lead + b * (setup.LeadMeters - opening.Lead),
            PreviewMeters = opening.Preview + b * (setup.PreviewMeters - opening.Preview),
            SupportReserve = opening.Support * (1 - b)
        };
    }

    private static Live234 Run234(Lab38 lab, Geometry215 g, Plan45 basis, Start47 start, Policy234 policy,
        string mode, double finish, Skill234 skill, Tune234 tune)
    {
        var inherited = Autonomous48(lab).Proposal;
        if (mode == "A")
        {
            long wall = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
            int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
            var run = RunLine47(lab, g, basis, start, inherited, finish);
            return new(run, [], new(Stopwatch.GetElapsedTime(wall).TotalSeconds, run.ControllerCpu, run.IntegrationCpu,
                GC.GetAllocatedBytesForCurrentThread() - bytes, GC.CollectionCount(0) - gen0, GC.CollectionCount(1) - gen1,
                GC.CollectionCount(2) - gen2, 0, 0, 0, 0));
        }

        long started = Stopwatch.GetTimestamp(), allocation = GC.GetAllocatedBytesForCurrentThread();
        int a0 = GC.CollectionCount(0), a1 = GC.CollectionCount(1), a2 = GC.CollectionCount(2);
        long primaryBytes = 0, probeBytes = 0, inverseBytes = 0, queueBytes = 0;
        var clock = start.Clock with { FinishMeters = finish };
        var world = new Propagator46(lab, g, clock, start.Seed);
        var queue = start.Queue;
        var decisions = new List<Decision234>();
        double review = Review47(start.ReviewAnchor, start.Seed.State.Time);
        long slot = (long)Math.Round((review - start.ReviewAnchor) / Cadence38);
        while (!world.Done)
        {
            var at = world.State;
            if (at.State.Time >= review - ReviewTolerance46)
            {
                if (Math.Abs(at.State.Time - review) > ReviewTolerance46)
                    throw new InvalidOperationException("Controller review crossed a clock edge.");
                long cpu = ThreadTicks43(), wall = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
                var last = world.Rows.LastOrDefault()?.Forces ?? start.Last;
                double edge = H36Footprint.Clearance(lab.Track, g, at.State);
                double ground = H36Footprint.GroundMargin(g, at.State);
                var x = Observe234(lab, g, at, last, queue.Length - at.State.Next, edge, ground);
                var offer = policy.Offer(lab, at.Distance, x, mode == "C", skill, tune);
                double proposalTime = Stopwatch.GetElapsedTime(wall).TotalMilliseconds;
                primaryBytes += GC.GetAllocatedBytesForCurrentThread() - bytes;
                string status = "outside learned domain";
                string? fallback = null;
                Command215? action = null;
                int probeSteps = 0;
                double probeTime = 0;
                if (offer.Action is { } primary)
                {
                    var proof = Probe(primary);
                    status = proof.Stop;
                    if (proof.Verified) action = primary;
                }
                bool issued = action.HasValue;
                int searches = 0;
                if (!issued)
                {
                    long inverseStart = GC.GetAllocatedBytesForCurrentThread();
                    var route = Route234(basis, inherited, at.Distance + skill.Anticipation);
                    var candidate = Choose44(lab, g, world.Model, H36Footprint, at, last, queue, route, basis);
                    inverseBytes += GC.GetAllocatedBytesForCurrentThread() - inverseStart;
                    searches = candidate.Note.ForecastSteps;
                    fallback = candidate.Note.Refusal ?? "proposed";
                    if (candidate.Command is { } local)
                    {
                        var proof = Probe(local);
                        fallback = proof.Stop;
                        if (proof.Verified) action = local;
                    }
                }
                var note = new StateDecision44(at.State.Time, at.Distance, basis.Id, action?.Bike.Drive ?? at.State.Command.Bike.Drive,
                    action?.Bike.SteeringRadians ?? x[17], x[1], x[4], x[0] * 3.6, x[2], ground,
                    Stopwatch.GetElapsedTime(wall).TotalMilliseconds, probeSteps + searches, issued ? 0 : 1,
                    action.HasValue ? null : "no verified primary or inverse action: " + (fallback ?? status));
                world.DecisionCpu += ThreadTicks43() - cpu;
                world.Decisions.Add(note);
                decisions.Add(new(note, offer.Technique, double.IsFinite(offer.Score) ? offer.Score : null,
                    status, fallback, probeSteps, probeTime, proposalTime, GC.GetAllocatedBytesForCurrentThread() - bytes, issued));
                if (action is not { } accepted) { world.Stop = note.Refusal!; break; }
                long oldQueue = GC.GetAllocatedBytesForCurrentThread();
                queue = [.. queue, new(review, review + skill.Reaction, accepted)];
                queueBytes += GC.GetAllocatedBytesForCurrentThread() - oldQueue;
                review = start.ReviewAnchor + ++slot * Cadence38;

                Certificate234 Probe(Command215 proposed)
                {
                    long probeWall = Stopwatch.GetTimestamp(), probeStart = GC.GetAllocatedBytesForCurrentThread();
                    var proof = Verify234(lab, g, world.Model, at, queue, proposed,
                        ReviewProbe234 + skill.Reaction - ReactionSeconds216, skill.Reaction);
                    probeSteps += proof.Steps;
                    probeTime += Stopwatch.GetElapsedTime(probeWall).TotalMilliseconds;
                    probeBytes += GC.GetAllocatedBytesForCurrentThread() - probeStart;
                    return proof;
                }
            }
            world.Advance(queue);
        }
        var result = world.Result(mode, start.Seed, queue);
        var cost = new Cost234(Stopwatch.GetElapsedTime(started).TotalSeconds, result.ControllerCpu, result.IntegrationCpu,
            GC.GetAllocatedBytesForCurrentThread() - allocation, GC.CollectionCount(0) - a0, GC.CollectionCount(1) - a1,
            GC.CollectionCount(2) - a2, primaryBytes, probeBytes, inverseBytes, queueBytes);
        return new(result, decisions.ToArray(), cost);
    }
}
