using System.Diagnostics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static readonly double[] Scales234 = [3, .7, .14, .2, .15, 1.2, .65, 200, 230, .20, 2.4,
        .07, .065, .055, 25, 25, 25, .085, .8, .045, 1];
    private static readonly int[] FitAxes234 = [0, 1, 2, 4, 5, 6, 9, 17];
    private const double OpeningEnd234 = 299;
    private const int BucketMeters234 = 4;
    private enum Technique234
    {
        StraightAcceleration, OutwardAlignment, Countersteering, HighSpeedPreparation, SlideInitiation,
        PoweredSlide, RollRecovery, ExitAcceleration, EmergencyRecovery
    }

    private sealed record Example234(string Source, double Station, double Key, Technique234 Technique,
        double[] Input, Command215 Active, Activation215[] Pending, Command215 Action, double Boundary,
        double Ground, int Work, double Seconds);
    private sealed record LocalFit234(int Bucket, double[][] Coefficients);
    private sealed record Library234(string Base234, double OfflineSeconds, int Verified, int Omitted,
        double ProbeSeconds, string[] Sources, Example234[] Examples, LocalFit234[] Fits);
    private sealed record Skill234(string Name, double Precision = 1, double Anticipation = 0, double Reaction = .05,
        double Recovery = 1, double SpinControl = 1, double Line = 0, double Risk = 1);
    private sealed record Tune234(double Outside = 0, double EarlyMeters = 0, double DriveGain = 0,
        double ReleaseLead = 0, double SlideDrive = 0, double Forward = 0, double RollGain = 1,
        double Exit = 0, double StartAt = -1e9, bool Athletic = false, double Strength = 1);
    private static readonly Skill234 Expert234 = new("reference");
    private static readonly Tune234 Neutral234 = new();

    private static double Phase234(double station) => station - Half44 * Math.Floor(station / Half44 + 1e-10);
    private static double Key234(double station) => station < OpeningEnd234 ? station : 400 + Phase234(station);
    private static int Bucket234(double key) => (int)Math.Floor(key / BucketMeters234);
    private static double[] Observe234(Lab38 lab, Geometry215 g, Checkpoint38 at, Forces215? last,
        int pending, double boundary, double ground)
    {
        var s = at.State;
        var body = lab.Course.Mark(s, g);
        var m = g.Motion(s);
        return [Speed38(s, g) / 3.6, body.Road.OffsetMeters,
            Difference38(Heading38(s), body.Road.Heading), Difference38(s.Pose.Yaw, body.Road.Heading),
            s.Pose.Roll, RollRate36(s, m.BodyRate), m.WorldRate.Z, last?.Front.Normal ?? 400,
            last?.Rear.Normal ?? 1000, last?.RearSlip ?? 0, s.Wheel * s.Wheel / (2000 * g.Base.WheelInertia),
            s.Rider.X, s.Rider.Y, s.Rider.Z, s.RiderMomentum.X, s.RiderMomentum.Y, s.RiderMomentum.Z,
            s.Steer, boundary, ground, pending];
    }

    private static Technique234 Tag234(Lab38 lab, double station, double[] x, Command215 command)
    {
        double phase = Phase234(station);
        if (x[19] < .018 || x[7] < 110 || Math.Abs(x[5]) > 1.4) return Technique234.EmergencyRecovery;
        if (phase > Half44 - 17)
            return x[0] * 3.6 >= 94 ? Technique234.HighSpeedPreparation : Technique234.Countersteering;
        if (phase > lab.Bend.Length + 12)
            return x[2] < -.025 ? Technique234.OutwardAlignment : Technique234.StraightAcceleration;
        if (phase < 24)
            return x[4] > -.35 ? Technique234.Countersteering : Technique234.SlideInitiation;
        if (phase > lab.Bend.Length - 12) return Technique234.ExitAcceleration;
        return command.Bike.Drive >= .35f && Math.Abs(x[3] - x[2]) >= .10
            ? Technique234.PoweredSlide : Technique234.RollRecovery;
    }

    private static void Train234(Lab38 lab, string output)
    {
        var watch = Stopwatch.StartNew();
        var g = Carrier234(lab);
        var guide = Autonomous48(lab).Proposal;
        var basis = Basis233(lab);
        var sources = new[] { ("nominal", Source234(lab, "runtime/C-runtime.json.gz")),
            ("B-100-0", Source46(lab, 232, "speed/B/B-100-0-commands.json.gz")),
            ("B-22", Source234(lab, "race/tapes/B-22.json.gz")) };
        var inputs = sources.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(w =>
        {
            var tape = Tape234(w.Item2);
            return (w.Item1, Tape: tape, Run: Replay48(lab, Carrier234(lab), tape));
        }).ToArray().ToList();
        var development = new[] { ("dev-wide", .32, .36), ("dev-inside", -1.03, -.34) }
            .AsParallel().AsOrdered().WithDegreeOfParallelism(2).Select(d =>
            {
                var plant = Carrier234(lab);
                double finish = 2 * Frame.LapMeters + PostMarkerMeters43;
                var start = Seed233(lab, plant, d.Item2, d.Item3);
                var run = RunLine47(lab, plant, basis, start, guide, finish);
                var clock = start.Clock with { FinishMeters = finish };
                var tape = Capture229(lab, plant, d.Item1, clock, run);
                Save(Path.Combine(output, d.Item1 + ".json.gz"), new { Tape = tape, Profile = ProfileLine47(lab, plant, run, 24) }, true);
                return (d.Item1, Tape: tape, Run: run);
            }).ToArray();
        inputs.AddRange(development);
        var cases = inputs.AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(input =>
        {
            var plant = Carrier234(lab);
            var model = lab.Engine(plant);
            int omit = 0, index = 0, comparisons = 0;
            var lines = new List<Example234>();
            var rejected = new List<string>();
            foreach (var command in input.Tape.Tape.Where(q => q.Requested >= input.Tape.Seed.State.Time - ReviewTolerance46))
            {
                var at = Review234(input.Run, input.Tape, command.Requested);
                double edge = H36Footprint.Clearance(lab.Track, plant, at.Seed.State);
                double floor = H36Footprint.GroundMargin(plant, at.Seed.State);
                var x = Observe234(lab, plant, at.Seed, at.Last, at.Queue.Length - at.Seed.State.Next, edge, floor);
                var proof = Verify234(lab, plant, model, at.Seed, at.Queue, command.Command);
                if (index++ % 48 == 0)
                {
                    var full = Verify234(lab, plant, model, at.Seed, at.Queue, command.Command, fullHistory: true);
                    if (proof != (full with { End = full.End with { Next = full.End.Next - at.Seed.State.Next } }))
                        throw new InvalidDataException("Compact forecast differs from the full command history.");
                    comparisons++;
                }
                if (!proof.Verified) { omit++; rejected.Add(proof.Stop); continue; }
                lines.Add(new(input.Item1, at.Seed.Distance, Key234(at.Seed.Distance),
                    Tag234(lab, at.Seed.Distance, x, command.Command), x, at.Seed.State.Command,
                    at.Queue.Skip(at.Seed.State.Next).ToArray(), command.Command,
                    proof.Boundary, proof.Ground, proof.Steps, ReviewProbe234));
            }
            Console.WriteLine($"{input.Item1}: {lines.Count} verified examples, {omit} omitted");
            return (Examples: lines.ToArray(), Omitted: omit, Comparisons: comparisons, Rejected: rejected.ToArray());
        }).ToArray();
        var examples = cases.SelectMany(x => x.Examples).ToArray();
        var fits = examples.GroupBy(e => Bucket234(e.Key)).Select(group =>
        {
            var center = group.ToArray();
            if (center.Length < 4) return null;
            var nearby = examples.Where(e => Math.Abs(e.Key - center[0].Key) < 7).ToArray();
            return new LocalFit234(group.Key, Fit234(nearby));
        }).OfType<LocalFit234>().ToArray();
        var library = new Library234(Base234, watch.Elapsed.TotalSeconds, examples.Length,
            cases.Sum(x => x.Omitted), ReviewProbe234, inputs.Select(x => x.Item1).ToArray(), examples, fits);
        Save(Path.Combine(output, "library.json.gz"), library, true);
        Save(Path.Combine(output, "library-summary.json"), new { library.OfflineSeconds, library.Verified,
            library.Omitted, library.Sources, Fits = fits.Length, CompactForecastParity = cases.Sum(c => c.Comparisons),
            OmittedReasons = cases.SelectMany(x => x.Rejected).GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count()),
            Coverage = Enum.GetValues<Technique234>().Select(t => new { Technique = t.ToString(), Count = examples.Count(x => x.Technique == t) }) });
    }

    private static double[][] Fit234(Example234[] group)
    {
        const int outputs = 5;
        int n = FitAxes234.Length + 1;
        var a = new double[n, n + outputs];
        var mean = FitAxes234.Select(k => group.Average(e => e.Input[k]) / Scales234[k]).ToArray();
        var measured = new double[n];
        measured[0] = 1;
        foreach (var e in group)
        {
            for (int j = 1; j < n; j++)
            {
                int k = FitAxes234[j - 1];
                measured[j] = e.Input[k] / Scales234[k] - mean[j - 1];
            }
            double[] y = [e.Action.Bike.SteeringRadians, e.Action.Bike.Drive, e.Action.Target.X, e.Action.Target.Y, e.Action.Target.Z];
            for (int j = 0; j < n; j++)
            {
                for (int k = 0; k < n; k++) a[j, k] += measured[j] * measured[k];
                for (int k = 0; k < outputs; k++) a[j, n + k] += measured[j] * y[k];
            }
        }
        // Regularize slopes only. The policy uses fitted derivatives around a verified exemplar.
        for (int j = 1; j < n; j++) a[j, j] += Math.Max(1, .2 * group.Length);
        for (int j = 0; j < n; j++)
        {
            double divisor = a[j, j];
            for (int k = j; k < n + outputs; k++) a[j, k] /= divisor;
            for (int i = 0; i < n; i++)
            {
                if (i == j) continue;
                double amount = a[i, j];
                for (int k = j; k < n + outputs; k++) a[i, k] -= amount * a[j, k];
            }
        }
        return Enumerable.Range(0, outputs).Select(y => Enumerable.Range(1, n - 1)
            .Select(j => a[j, n + y]).ToArray()).ToArray();
    }
}
