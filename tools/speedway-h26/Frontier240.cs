using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Frontier240(Lab38 lab, string output, string previous)
    {
        var atlas = Atlas240(lab);
        var (standing, _) = Seed240(lab, "standing");
        var (rolling, _) = Seed240(lab, "rolling-C");
        var initial = ReadPlain214<JsonElement>(Path.Combine(previous, "finalists.json"));
        var shortlist = initial.GetProperty("Finalists").Deserialize<Policy240[]>(Json)!.ToList();
        var result70 = ReadPlain214<JsonElement>(Path.Combine(previous, "band-70.json"))
            .GetProperty("Rows").Deserialize<Result240[]>(Json)!;
        var elites = result70.Where(x => x.Qualified || x.Score.Time.HasValue && x.Score.MinimumBendKph >= 68)
            .OrderBy(x => x.Score.Time).Take(8).Select(x => x.Policy).ToArray();
        foreach (var band in new[] { 75, 80, 85, 90 })
        {
            var proposals = Enumerable.Range(0, 72).Select(i =>
            {
                double U(int radix) => Radical47(i + 1, radix);
                var parent = elites[i % elites.Length];
                var tune = parent.Tune with { Id = $"frontier-{band}-{i:00}", CornerKph = band - 2.8 + 3.65 * U(3),
                    StraightKph = band + 4 + 8 * U(5),
                    Line = Math.Clamp(parent.Tune.Line + .30 * (U(7) - .52), .37, .82),
                    LeadMeters = Math.Clamp(parent.Tune.LeadMeters + 16 * (U(11) - .50), 11, 40),
                    Damping = Math.Clamp(parent.Tune.Damping + 9 * (U(13) - .50), 5, 16),
                    SteeringHorizon = Math.Clamp(parent.Tune.SteeringHorizon + .068 * (U(17) - .50), .071, .176),
                    LeanScale = Math.Clamp(parent.Tune.LeanScale + .22 * (U(19) - .50), .87, 1.22),
                    Posture = .018 + .11 * U(23) };
                return i % 3 == 0 ? new Policy240(tune, LateralMode240.Fixed, 9.5 + 5.2 * U(29), false, 0, 0, 0, 0, 9) :
                    parent with { Tune = tune, InwardLimit = 9.8 + 4.3 * U(29),
                        MoveWide = .14 * U(31), BrakeRate = i % 4 == 2 ? 2.3 + 1.6 * U(37) : 0 };
            }).ToArray();
            var qualified = Try(standing, proposals, band, $"target-{band}").Where(x => x.Qualified).ToArray();
            if (qualified.Length == 0) break;
            shortlist.AddRange(qualified.Take(6).Select(x => x.Policy));
            elites = qualified.Take(6).Select(x => x.Policy).ToArray();
        }
        foreach (double peak in new[] { 80d, 90d, 100d, 105d, 110d })
        {
            var proposals = Enumerable.Range(0, 60).Select(i =>
            {
                double U(int radix) => Radical47(i + 1, radix);
                var p = elites[i % elites.Length];
                var tune = p.Tune with { Id = $"fly-{peak:0}-{i:00}", CornerKph = 66 + 5.5 * U(2),
                    StraightKph = peak + 7 * (U(3) - .45), Line = Math.Clamp(p.Tune.Line + .15 * (U(5) - .50), .40, .78),
                    LeadMeters = Math.Clamp(p.Tune.LeadMeters + 14 * (U(7) - .47), 12, 39),
                    Damping = Math.Clamp(p.Tune.Damping + 7 * (U(11) - .45), 5, 17) };
                return p with { Tune = tune, Mode = i % 5 == 0 ? LateralMode240.Viability : LateralMode240.Contact,
                    InwardLimit = 10.1 + 4.3 * U(13), PreviewCost = .12 + .38 * U(17),
                    BrakeRate = 1.75 + 3.5 * U(19), MoveWide = .08 + .13 * U(23), Slide = 0 };
            }).ToArray();
            var evaluated = Try(rolling, proposals, 65, $"fly-{peak:0}");
            shortlist.AddRange(evaluated.Where(x => x.Qualified).Take(2).Select(x => x.Policy));
            if (!evaluated.Any(x => x.Qualified && x.PeakStraight >= peak - 2)) break;
        }
        Save(Path.Combine(output, "finalists.json"), new { Finalists = shortlist.Distinct().ToArray() });

        Result240[] Try(Root240 root, Policy240[] p, double band, string group)
        {
            var pool = p.AsParallel().AsOrdered().WithDegreeOfParallelism(6)
                .Select(p => Run240(lab, root, p, atlas, 1, .01, false, qualifyKph: band).Row)
                .DistinctBy(r => r.CommandDigest).OrderByDescending(x => x.Qualified).ThenBy(x => x.Score.Time ?? double.PositiveInfinity)
                .ThenByDescending(x => x.EndStation).ToArray();
            foreach (var candidate in pool.Take(3).Concat(pool.OrderByDescending(x => x.PeakStraight).Take(1))
                .Concat(pool.Where(x => x.Qualified).OrderByDescending(x => x.PeakStraight).Take(2)).DistinctBy(x => x.Id))
                Archive240(lab, output, Run240(lab, root, candidate.Policy, atlas, 1, .01, true, qualifyKph: band), true);
            Save(Path.Combine(output, group + ".json"), new { Group = group, Requested = p.Length, Unique = pool.Length, Kph = band, Rows = pool });
            Console.WriteLine(FormattableString.Invariant($"{group}: {pool.Count(x => x.Qualified)}/{pool.Length}, highest qualified peak {pool.Where(x => x.Qualified).Select(x => x.PeakStraight).DefaultIfEmpty().Max():F1}"));
            return pool;
        }
    }
}
