using System.Diagnostics;
using System.Text.Json;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Study236(string checkout, string output, string[] arguments)
    {
        var lab = MakeLinkLab40(checkout);
        switch (arguments.FirstOrDefault())
        {
            case "references": References236(lab, output); break;
            case "envelope": Envelope236(lab, output); break;
            case "exact": Exact236(lab, output, arguments.ElementAtOrDefault(1)); break;
            case "targeted": Targeted236(lab, output); break;
            case "outside": Outside236(lab, output); break;
            case "reduced": Reduced236(lab, output); break;
            case "runtime" when arguments.Length == 2: Runtime236(lab, output, arguments[1]); break;
            default: throw new ArgumentException("Expected references, envelope, exact, targeted, outside, reduced or runtime with the reduced results path.");
        }
    }

    private static string Source236(Lab38 lab, string suffix) => Path.Combine(lab.Root,
        "data", "experiments", "speedway235", suffix);

    private sealed record SourceMotion236(string Id, Geometry215 Plant, Tape48 Tape, CanonicalRun46 Replay);
    private static SourceMotion236 Load236(Lab38 lab, string id, string file, Geometry215 plant)
    {
        var tape = Tape234(file);
        var run = Replay48(lab, plant, tape);
        var dig = Digest46(lab, plant, tape.Clock, run);
        if (dig.Boundary != tape.Expected.Boundary || dig.Ground != tape.Expected.Ground)
            throw new InvalidDataException($"Swept minima differ for {id}.");
        return new(id, plant, tape, run);
    }

    private static SourceMotion236 Nominal236(Lab38 lab) =>
        Load236(lab, "C-nominal", Source234(lab, "runtime/C-runtime.json.gz"), Carrier234(lab));
    private static SourceMotion236 Matched236(Lab38 lab) =>
        Load236(lab, "matched-refine-10", Source236(lab, "sport/matched-refine-10.json.gz"), Carrier234(lab));
    private static SourceMotion236 CompleteB236(Lab38 lab) =>
        Load236(lab, "B-100-0", Source236(lab, "causal/controls/B-100-0.json.gz"), Carrier234(lab));

    private static Start47 ReviewAt236(SourceMotion236 source, Checkpoint38 seed)
    {
        var start = Review234(source.Replay, source.Tape, seed.State.Time);
        if (start.Seed != seed) throw new InvalidDataException($"Unmatched state in {source.Id}.");
        return start;
    }

    private static SourceMotion236 HighSource236(Lab38 lab, int target)
    {
        string id = target == 110 ? "recourse-03" : "recourse-53";
        return Load236(lab, id, Source236(lab, $"causal/controls/{id}.json.gz"), Carrier234(lab));
    }

    private static Checkpoint38 HighRoot236(Lab38 lab, int target) =>
        ReadPlain214<JsonElement>(Source236(lab, $"causal/envelope/root-{target}.json"))
            .GetProperty("Seed").Deserialize<Checkpoint38>(Json)!;

    private static void References236(Lab38 lab, string output)
    {
        var plant = Carrier234(lab);
        var factorial = Enumerable.Range(0, 8).Select(i => $"D{(i >> 2) & 1}S{(i >> 1) & 1}P{i & 1}")
            .Append("historical-success-all-axes").Select(id => (id, File: $"causal/factorial/{id}.json.gz"));
        var early = new[] { "early-0-08", "early-0-11", "early-1-08", "early-1-11", "early-4-08", "early-4-09" }
            .Select(id => (id, File: $"early/{id}.json.gz"));
        var inputs = new[] { ("continuation-00", "sport/continuation/continuation-00.json.gz") }
            .Concat(factorial).Concat(early).AsParallel().AsOrdered().WithDegreeOfParallelism(5)
            .Select(x => Load236(lab, x.Item1, Source236(lab, x.Item2), Carrier234(lab))).ToList();
        var nominal = Nominal236(lab);
        var b = CompleteB236(lab);
        var matched = Matched236(lab);
        var highest = Tape234(Source46(lab, 229, "limit/limit-17-875.json.gz"));
        var stock = lab.Geometry(true);
        var historical = Replay48(lab, stock, highest);
        var high110 = HighSource236(lab, 110);
        var high120 = HighSource236(lab, 120);
        inputs.AddRange([nominal, b, matched, high110, high120, new("limit-17-875", stock, highest, historical)]);
        var rows = inputs.Select(x => new { x.Id, Exact = true, CommandOnly = true, x.Tape.Seed, x.Tape.Expected,
            Actual = Digest46(lab, x.Plant, x.Tape.Clock, x.Replay),
            MinimumSweptBoundary = x.Replay.Motion.Flight.Boundary, MinimumHardPart = x.Replay.Motion.Flight.Ground }).ToArray();
        var roots = new[] { (110, high110), (120, high120) }.Select(x =>
        {
            var start = ReviewAt236(x.Item2, HighRoot236(lab, x.Item1));
            return new { Band = x.Item1, start.Seed, start.Last, start.Seed.State.Command,
                Pending = start.Queue.Skip(start.Seed.State.Next), Kph = Speed38(start.Seed.State, plant) };
        }).ToArray();
        Save(Path.Combine(output, "references.json"), new { Cases = rows, HighSpeedRoots = roots });
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window;
        Save(Path.Combine(output, "geometry-audit.json.gz"), new
        {
            Convention = "Physical width is measured from the inner kerb. Road offset zero is the measurement line one metre outside the inner kerb.",
            Samples = new[] { b, matched, inputs.Single(x => x.Id == "continuation-00"), inputs[^1] }.Select(x =>
            {
                var f = x.Replay.Motion.Flight;
                var m = RecordC236(lab, x.Plant, f, x.Tape.Seed, w, 10);
                return new { x.Id, Samples = m.Profile.Where(p => p.Station >= w.Exit && p.Station < w.Finish + 20)
                    .Select(p => new { p.Station, p.Measurement,
                        Legacy235 = (p.Measurement.InnerMeters - TrackFrame.MeasurementLineFromInnerMeters) / p.Measurement.WidthMeters,
                        Legacy230 = p.Measurement.Fraction, p.Outer, p.SweptOuter, p.Drive, p.Outward }),
                    m.Corridor, m.Corrections };
            })
        }, true);
    }

    private sealed record Posture239(double Pitch, double PitchRate, double Height, double HeaveRate, Vec215 Rider, Vec215 RiderRate, double Ground, double SweepGround);
    private sealed record MotionDetail238(double FrontCapacity, double RearCapacity, Vec215 BootForce, Vec215 BootArm,
        double BootDissipation, double SoilNewtons, double EnginePower, double Pumping, double Clutch, double Bearing,
        double Resistance, Vec215 RiderForce, double RiderPower);

    private readonly record struct Motion236(double Time, double Station, double X, double Y, double Kph, double Drive,
        PhysicalTrackPosition Measurement, double Outer, double SweptOuter, double Outward, double Along,
        double Heading, double Direction, double Roll, double RollRate, double Steering, double SteeringRate,
        double Curvature, double FrontNormal, double RearNormal, double RearSlip, double FrontFx, double FrontFy,
        double RearFx, double RearFy, double Rpm, double RearOmega, double TyreWatts, double LossWatts, double Step)
    {
        public Posture239? Attitude239 { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public double YawRate { get; init; }
        public double RearSlipAngle { get; init; }
        public double FrontSlipAngle { get; init; }
        public double BootNormal { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public MotionDetail238? Detail238 { get; init; }
    }
    private sealed record Summary236(double ReachedStation, double AcceptedSeconds, double PathMeters, double? Time,
        double? PeakKph, double? EntryKph, double? MinimumBendKph, double? ExitKph, double? Plus22Kph,
        double LossJoules, double TyreLossJoules, double Boundary, double Ground, double Corridor, int Corrections,
        double? PrincipalReleaseStation, PhysicalTrackPosition? ReleasePosition, double? ReleaseOuter,
        double? ReleaseKph, string Stop, int Steps);
    private sealed record Trace236(Motion236[] Profile, Summary236 Score, double Corridor, int Corrections);

    private static Trace236 RecordC236(Lab38 lab, Geometry215 g, Flight38 f, Checkpoint38 root, Window48 w, int stride)
    {
        double old = Outer231(lab, g, root.State);
        var rows = f.Steps.Select((r, i) =>
        {
            var s = r.After;
            var mark = lab.Course.Mark(s, g).Road;
            var m = g.Motion(s);
            var tyre = r.Forces;
            double outer = Outer231(lab, g, s);
            double swept = RacingLineGeometry.SweptClearanceLowerBound(old, outer, H36Footprint.TransportBounds(g, r).Boundary);
            old = outer;
            double speed = Speed38(s, g);
            return new Motion236(s.Time, f.Distances[i], s.Center.X, s.Center.Y, speed,
                r.Before.Command.Bike.Drive, Frame.PhysicalPosition(mark), outer, swept, Outward231(s, g, mark.Heading),
                (speed - Speed38(r.Before, g)) / (3.6 * r.Plan.Duration), s.Pose.Yaw, Heading38(s), s.Pose.Roll,
                RollRate36(s, m.BodyRate), s.Steer, tyre.SteerRate, Inward229(g, r) / Math.Max(1e-8, Math.Pow(speed / 3.6, 2)),
                tyre.Front.Normal, tyre.Rear.Normal, tyre.RearSlip, tyre.Front.Longitudinal, tyre.Front.Lateral,
                tyre.Rear.Longitudinal, tyre.Rear.Lateral, tyre.EngineRpm, s.Wheel / g.Base.WheelInertia - m.BodyRate.Y,
                Math.Max(0, tyre.SlideLoss + tyre.Drag.Dot(r.Midpoint.Momentum / g.Base.Mass)), tyre.Loss, r.Plan.Duration)
            {
                YawRate = RollDynamics237.FromWorld(s.Pose.Yaw, s.Pose.Pitch, m.WorldRate).Yaw,
                RearSlipAngle = Slip(tyre.Rear.Patch), FrontSlipAngle = Slip(tyre.Front.Patch),
                BootNormal = tyre.LeftFoot?.Force.Z ?? 0
            };
        }).ToArray();
        return Summarize236(rows, root.State.Time, root.Distance, root.State.Center.Plane, f.Boundary, f.Ground, f.Stop, w, stride);

        static double Slip(Patch215 patch) => Math.Atan2(patch.Velocity.Dot(patch.Side),
            Math.Max(.15, Math.Abs(patch.Velocity.Dot(patch.Forward))));
    }

    private static Trace236 Summarize236(Motion236[] rows, double start, double startStation, Vec214 position,
        double boundary, double ground, string stop, Window48 w, int stride)
    {
        double path = 0, active = 0, longest = 0, energy = 0, tyre = 0;
        int corrections = 0;
        var p = position;
        Motion236? release = null;
        double drop = .12;
        var straight = new List<Motion236>();
        var bend = new List<Motion236>();
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            var xy = new Vec214(r.X, r.Y);
            double ds = (xy - p).Norm;
            p = xy;
            if (r.Station <= w.Finish || i == 0 || rows[i - 1].Station < w.Finish)
            {
                path += ds;
                energy += r.LossWatts * r.Step;
                tyre += r.TyreWatts * r.Step;
            }
            if (r.Station >= w.Exit && r.Station <= w.Entry)
            {
                straight.Add(r);
                if (Math.Abs(r.SteeringRate) > .5 && Math.Abs(r.Outward) > 1) corrections++;
                bool useful = r.Measurement.Fraction >= .81 && r.Outer <= 1.55 && r.SweptOuter >= .50 &&
                    Math.Abs(r.Outward) < .75 && Math.Abs(r.RollRate) < .7 && r.Along > .5;
                active = useful ? active + ds : 0;
                longest = Math.Max(longest, active);
                if (i > 0 && rows[i - 1].Drive - r.Drive > drop)
                {
                    drop = rows[i - 1].Drive - r.Drive;
                    release = r;
                }
            }
            if (r.Station >= w.Entry && r.Station <= w.NextExit) bend.Add(r);
        }
        double? At(double station, Func<Motion236, double> metric)
        {
            int k = Array.FindIndex(rows, r => r.Station >= station);
            if (k < 0 || station < startStation) return null;
            if (k == 0) return metric(rows[k]);
            var a = rows[k - 1];
            var b = rows[k];
            return metric(a) + (metric(b) - metric(a)) * Math.Clamp((station - a.Station) /
                Math.Max(1e-9, b.Station - a.Station), 0, 1);
        }
        var end = rows.LastOrDefault();
        var score = new Summary236(rows.Length == 0 ? startStation : end.Station, rows.Length == 0 ? 0 : end.Time - start,
            path, At(w.Finish, r => r.Time - start), straight.Count == 0 ? null : straight.Max(r => r.Kph),
            At(w.Entry, r => r.Kph), bend.Count == 0 ? null : bend.Min(r => r.Kph), At(w.NextExit, r => r.Kph), At(w.Finish, r => r.Kph),
            energy, tyre, boundary, ground, longest, corrections, release?.Station, release?.Measurement, release?.Outer,
            release?.Kph, stop, rows.Length);
        return new(rows.Where((r, i) => i % stride == 0 || i == rows.Length - 1 ||
            (i > 0 && r.Drive != rows[i - 1].Drive)).ToArray(), score, longest, corrections);
    }
}
