using CoreSim;
using CoreSim.PhysicalSpace;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static double Grip236(double mass) => LoadBasedTyreGrip.Budget((float)mass, Surface.SampleSurface(0, 2),
        Physics.TwoContactBike ?? TwoContactBikeParameters.Default, Physics.LoadBasedTyres).EffectiveFrictionCoefficient *
        Settings202("H28-F").GripScale;

    private sealed record PaceBound236(string Assumptions, double KphAtStart, double StraightPeakKph, double EntryKph,
        double MinimumBendKph, double ExitKph, double Plus22Kph, double TimeSeconds, double EntryDissipationJoules,
        double NaturalEntryLossJoules, double[] SpeedKph, double[] InwardForce, double[] LongitudinalAvailable,
        double[] PassiveDeceleration);
    private sealed record LineBound236(string Id, double EntryFraction, double ApexFraction, double ExitFraction,
        double EntryLead, double ExitExtension, double Clearance, double Meters, double HeadingRadians,
        double[] Station, Vec214[] XY, double[] Curvature, double[] SpeedBins, double[] PeakInwardRequirement,
        PaceBound236[] Bounds);

    private static void Envelope236(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        double mu = Grip236(g.Base.Mass);
        var seed = Tape234(Source236(lab, "sport/matched-refine-10.json.gz")).Seed;
        var w = Original229(lab, "recovery", "recovery-21").Trial.Window with { Start = seed.Distance };
        double start = w.Start;
        double startSpeed = Speed38(seed.State, g) / 3.6;
        var stations = Enumerable.Range(0, (int)Math.Ceiling((w.Finish - start) / .30) + 1)
            .Select(i => Math.Min(w.Finish, start + .30 * i)).ToArray();
        const double disk = SpatialBike36.FastDiskRadius;
        const double centerMargin = disk + .55;
        var bounds = Enumerable.Range(0, 36).Select(i =>
        {
            double entry = new[] { .56, .64, .72, .78 }[i % 4];
            double apex = new[] { .22, .37, .52 }[(i / 4) % 3];
            double exit = new[] { .53, .68, .77 }[(i / 12) % 3];
            double lead = 9 + 25 * Radical47(i + 1, 3), extend = 9 * Radical47(i + 1, 5);
            var positions = stations.Select(s =>
            {
                var road = Frame.RoadAt(s, 0);
                double width = Frame.PhysicalWidthMeters(road);
                double lane;
                if (s < w.Entry - lead)
                    lane = .48 + (entry - .48) * Smooth37((s - start) / Math.Max(1, w.Entry - lead - start));
                else if (s <= w.Apex)
                    lane = entry + (apex - entry) * Smooth37((s - w.Entry + lead) / (w.Apex - w.Entry + lead));
                else
                    lane = apex + (exit - apex) * Smooth37((s - w.Apex) / (w.NextExit + extend - w.Apex));
                double inner = Math.Clamp(lane * width, centerMargin, width - centerMargin);
                var (xy, _) = Frame.At(s, inner - TrackFrame.MeasurementLineFromInnerMeters);
                return new Vec214(xy.X, xy.Y);
            }).ToArray();
            var segments = positions.Zip(positions.Skip(1), (a, b) => b - a).ToArray();
            var lengths = segments.Select(x => x.Norm).ToArray();
            var headings = segments.Select(x => Math.Atan2(x.Y, x.X)).ToArray();
            var curves = stations.Select((_, j) => j == 0 || j == stations.Length - 1 ? 0 :
                Difference38(headings[j], headings[j - 1]) / ((lengths[j] + lengths[j - 1]) * .5)).ToArray();
            var edge = positions.Select(x => lab.Track.ProjectedClearance([new MechanicalCapsule(new(x.X, x.Y), new(x.X, x.Y), disk)])).ToArray();
            var swept = lengths.Select((d, j) => RacingLineGeometry.SweptClearanceLowerBound(edge[j], edge[j + 1], d)).Min();
            if (swept < .50 || lengths.Any(d => d < 1e-6)) return null;
            var speedBins = new[] { 90d, 100, 105, 110, 115, 120, 130 };
            double curvatureMax = curves.Max(Math.Abs);
            return new LineBound236($"line-{i:00}", entry, apex, exit, lead, extend, swept, lengths.Sum(),
                headings.Zip(headings.Skip(1), (a, b) => Difference38(b, a)).Sum(), stations, positions, curves, speedBins,
                speedBins.Select(v => curvatureMax * Math.Pow(v / 3.6, 2)).ToArray(),
                [SpeedBound("optimistic", 1, 1, 1.0, .90), SpeedBound("conservative", .82, .88, .75, .24),
                 SpeedBound("closed-throttle-only", .82, .88, .75, 0), SpeedBound("bank-sensitivity", 1, 1, 1.0, .90, .06)]);

            PaceBound236 SpeedBound(string condition, double gripShare, double driveShare, double maxRearBrake,
                double inducedSlip, double bankSlope = 0)
            {
                double mass = g.Base.Mass, radius = g.Base.Radius, ratio = lab.Fixture.Ratio;
                double wheelbase = g.Base.FrameFront.X - g.Base.FrameRear.X, height = .54;
                double rearStatic = mass * Gravity216 * g.Base.FrameFront.X / wheelbase;
                // Lower simple ceiling is only the stock crank's zero-net-driving-speed root, not a racing speed setting.
                double free = Enumerable.Range(1, 1600).Select(n => n * .05).First(v => v > 18 && WheelDrive(v) <= Drag(v));
                double friction = mu * gripShare;
                var speed = curves.Select(k =>
                {
                    double bank = Bank(k);
                    double alongLimit = Gravity216 * (friction + Math.Sign(k) * bank) /
                        (1 - friction * Math.Sign(k) * bank);
                    return Math.Min(free, Math.Sqrt(alongLimit / Math.Max(1e-8, Math.Abs(k))));
                }).ToArray();
                double[] coast = new double[speed.Length], force = new double[speed.Length];
                bool onlyCoast = condition == "closed-throttle-only";
                for (int pass = 0; pass < 9; pass++)
                {
                    for (int j = speed.Length - 2; j >= 0; j--)
                    {
                        double u = speed[j + 1];
                        var (reserve, natural) = Forces(u, curves[j + 1]);
                        double available = onlyCoast ? natural : Math.Min(natural + inducedSlip * reserve, maxRearBrake * reserve + Drag(u));
                        speed[j] = Math.Min(speed[j], Math.Sqrt(u * u + 2 * lengths[j] * available / mass));
                    }
                    speed[0] = Math.Min(speed[0], startSpeed);
                    for (int j = 0; j < speed.Length - 1; j++)
                    {
                        double u = speed[j];
                        var (reserve, _) = Forces(u, curves[j]);
                        double rear = Math.Clamp(rearStatic + (WheelDrive(u) - Drag(u)) * height / wheelbase, 0, mass * Gravity216);
                        double driveForce = Math.Min(WheelDrive(u) * driveShare, Math.Min(reserve, rear * mu * gripShare));
                        speed[j + 1] = Math.Min(speed[j + 1], Math.Sqrt(Math.Max(.01,
                            u * u + 2 * lengths[j] * (driveForce - Drag(u)) / mass)));
                    }
                }
                for (int j = 0; j < speed.Length; j++) (force[j], coast[j]) = Forces(speed[j], curves[j]);
                int previousExit = Array.FindIndex(stations, s => s >= w.Exit);
                int entryIndex = Array.FindIndex(stations, s => s >= w.Entry);
                int apexIndex = Array.FindIndex(stations, s => s >= w.Apex);
                int exitIndex = Array.FindIndex(stations, s => s >= w.NextExit);
                int peak = Enumerable.Range(previousExit, entryIndex - previousExit + 1).MaxBy(j => speed[j]);
                int low = Enumerable.Range(entryIndex, exitIndex - entryIndex + 1).MinBy(j => speed[j]);
                double turnLoss = .5 * mass * Math.Max(0, speed[peak] * speed[peak] - speed[apexIndex] * speed[apexIndex]);
                double passive = Enumerable.Range(peak, Math.Max(0, apexIndex - peak))
                    .Sum(j => coast[j] * lengths[j]);
                return new(condition, speed[0] * 3.6, speed[peak] * 3.6, speed[entryIndex] * 3.6, speed[low] * 3.6,
                    speed[exitIndex] * 3.6, speed[^1] * 3.6, lengths.Select((d, j) => 2 * d / (speed[j] + speed[j + 1])).Sum(),
                    turnLoss, passive, speed.Select(v => v * 3.6).ToArray(), speed.Select((v, j) => mass * v * v * curves[j]).ToArray(),
                    force, coast.Select(n => n / mass).ToArray());

                double WheelDrive(double v) => Math.Max(0, Engine500.Torque(v / radius * ratio * 30 / Math.PI) *
                    ratio * Engine500Parameters.Default.Efficiency / radius);
                static double Drag(double v) => LongitudinalDynamics.ProvisionalBaseResistanceForceNewtons +
                    LongitudinalDynamics.ProvisionalQuadraticResistanceCoefficient * v * v;
                (double Reserve, double Coast) Forces(double v, double k)
                {
                    double bank = Bank(k), cos = 1 / Math.Sqrt(1 + bank * bank), sin = bank * cos;
                    double a = v * v * k;
                    double total = friction * mass * (Gravity216 * cos + a * sin);
                    double fy = mass * (a * cos - Gravity216 * sin);
                    double reserve = Math.Sqrt(Math.Max(0, total * total - fy * fy));
                    double pump = GamePhysics232.Find("B").Pumping * v / radius * ratio * ratio / radius;
                    return (reserve, Math.Min(reserve, pump) + Drag(v));
                }
                double Bank(double curvature) => bankSlope * Smooth37(Math.Abs(curvature) / .025);
            }
        }).OfType<LineBound236>().ToArray();
        Save(Path.Combine(output, "envelope.json.gz"), new { Geometry = Frame.Track.Geometry, Frame.LapMeters,
            MinimumStraightWidth = Frame.PhysicalWidthMeters(Frame.RoadAt(w.Exit + 18, 0)), Mass = g.Base.Mass,
            EffectiveFriction = mu, FootprintDisk = disk, MatchedStartKph = startSpeed * 3.6, Window = w, Lines = bounds }, true);
        Console.WriteLine($"Geometric lines with conservative disk sweep: {bounds.Length}/36");
    }
}
