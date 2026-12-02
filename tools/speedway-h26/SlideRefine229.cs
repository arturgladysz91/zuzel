namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void RefineSlide229(Lab38 lab, Geometry215 g, string output)
    {
        var source = Original229(lab, "recovery", "recovery-01");
        var w = source.Trial.Window;
        var original = Replay48(lab, g, source.Tape, schedule: true);
        var history = original.Motion.Flight;
        int cut = Reviews48(original, source.Tape.Clock).Last(i => history.Distances[i] < w.Exit + 12);
        var start = AtReview48(original, source.Tape.Clock, cut);
        var clock = End229(start.Clock, history.Final.State.Time + .5, w.Finish);
        var minimum = PrefixMinima48(lab, g, history, 0)[cut];
        var cases = (from end in new[] {20d, 30, 40, 50} from drive in new[] {.035f, .075f, .125f}
            from steering in new[] {-.004, -.002, 0d, .002, .004} select (end, drive, steering))
            .AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(job =>
        {
            var (end, drive, steering) = job;
            string id = FormattableString.Invariant($"trim-{end:00}-{drive * 1000:000}-{steering * 1000 + 4:00}");
            var world = new Propagator46(lab, g, clock, start.Seed);
            var issued = start.Queue;
            double entryTime = double.NaN;
            int modified = 0;
            while (!world.Done)
            {
                double now = world.State.State.Time;
                if (issued.Length < source.Tape.Tape.Length && now >= source.Tape.Tape[issued.Length].Requested - ReviewTolerance46)
                {
                    var archived = source.Tape.Tape[issued.Length];
                    if (Math.Abs(now - archived.Requested) > ReviewTolerance46)
                        throw new InvalidOperationException("A request missed its original review instant.");
                    double offset = world.State.Distance - w.Exit;
                    if (offset >= 13 && offset < end)
                    {
                        var command = archived.Command;
                        var state = world.State.State;
                        double rate = RollRate36(state, g.Motion(state).BodyRate);
                        var f = world.Rows.LastOrDefault()?.Forces ?? start.Last;
                        if (f?.Front.Normal > 100 && Math.Abs(rate) < 1.65 && H36Footprint.GroundMargin(g, state) > .035)
                        {
                            double blend = Smooth37((offset - 13) / 4) * Smooth37((end - offset) / 3);
                            archived = archived with { Command = command with { Bike = new(
                                (float)Steering39(command.Bike.SteeringRadians + blend * steering),
                                (float)Math.Clamp(command.Bike.Drive + blend * drive, 0, 1)) } };
                            if (archived != source.Tape.Tape[issued.Length]) modified++;
                        }
                    }
                    issued = [.. issued, archived];
                }
                if (double.IsNaN(entryTime) && world.State.Distance >= w.Entry) entryTime = now;
                world.Advance(issued);
            }
            var run = world.Result(id, start.Seed, issued);
            var joined = Join48(original, run, source.Tape.Seed, 0, cut + 1, minimum);
            var metrics = Observe48(g, joined, w);
            var result = new { Id = id, ReleaseMeters = end, AddedDrive = drive, SteeringOffset = steering,
                ModifiedRequests = modified, Metrics = metrics, EntryTime = double.IsNaN(entryTime) ? null : (double?)entryTime,
                Rejected = DescribeRejection45(g, run.Rejected) };
            Save(Path.Combine(output, id + ".json.gz"), new { Result = result, Tape = Capture229(lab, g, id, clock, joined),
                Profile = ProfileLine47(lab, g, joined, 12) }, true);
            return result;
        }).ToArray();
        Save(Path.Combine(output, "refinements.json"), cases);
    }
}
