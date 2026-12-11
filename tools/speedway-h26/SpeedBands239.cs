using System.Text.Json;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void SpeedBands239(Lab38 lab, string output, string benchmark)
    {
        var doc = Read199<JsonElement>(benchmark);
        var source = doc.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
        var template = doc.GetProperty("Tune").Deserialize<Tune239>(Json)!;
        var model = Plant238(lab, Carrier234(lab), source.Variant);
        var window = PhysicalBend239(source.Source);
        var pending = doc.GetProperty("Pending").Deserialize<Activation215[]>(Json)!;
        var queue = source.Commands.Take(source.Initial.Next).Concat(pending).ToArray();
        const double mesh = .01;
        double until = source.Initial.Time + 40;
        var stages = new List<object>();
        foreach (int kph in new[] { 45, 50, 60, 70, 80, 90 })
        {
            (double Line, double Lean, double Lead)[] variations = [(0, 0, 0), (.06, -.06, 3), (-.06, .06, -2), (.10, -.10, 5)];
            var rows = variations.Select((p, index) =>
            {
                var tune = template with { Id = $"band-{kph}-{index}", CornerKph = kph, StraightKph = kph + 8,
                    Line = template.Line + p.Line, LeanScale = template.LeanScale + p.Lean, LeadMeters = template.LeadMeters + p.Lead };
                var run = RunReduced236(lab, model, source.Initial, source.Station, queue, mesh, until, window.Finish, source.Anchor,
                    (s, station, road, f) => Command239(model, tune, s, station, road, f, queue), posture239: true);
                var score = Summarize236(run.Motion, source.Initial.Time, source.Station, source.Initial.XY,
                    run.MinimumBoundary, run.MinimumGround, run.Stop, window, 5).Score;
                bool qualifies = score.Time.HasValue && score.MinimumBendKph >= kph - 4 && score.Plus22Kph > score.ExitKph + 1;
                return (Tune: tune, Run: run, Score: score, Qualified: qualifies);
            }).OrderByDescending(x => x.Qualified).ThenBy(x => x.Score.Time ?? double.PositiveInfinity)
                .ThenByDescending(x => x.Run.Station).ToArray();
            var best = rows[0];
            CheckReduced238(lab, model, best.Run, source.Station, mesh, until, window.Finish, source.Anchor);
            var receipt = source with { Mesh = mesh, Until = until, Finish = window.Finish, Commands = best.Run.Commands,
                Digest = best.Run.Digest, Stop = best.Run.Stop, EndStation = best.Run.Station,
                Boundary = best.Run.MinimumBoundary, Ground = best.Run.MinimumGround };
            Save(Path.Combine(output, $"band-{kph}.json.gz"), new { best.Tune, Receipt = receipt, best.Score,
                best.Qualified, best.Run.Motion, best.Run.End, best.Run.Energy, Pending = pending, CommandOnly = true }, true);
            stages.Add(new { Kph = kph, Best = best.Tune.Id, best.Qualified, Rows = rows.Select(x =>
                new { x.Tune, x.Qualified, x.Score, x.Run.Digest }).ToArray() });
            Console.WriteLine($"{kph} km/h: {rows.Count(x => x.Score.Time.HasValue)} complete and {rows.Count(x => x.Qualified)} advance");
            if (!best.Qualified) break;
        }
        Save(Path.Combine(output, "speed-bands.json"), new { Window = window, Stages = stages });
    }
}
