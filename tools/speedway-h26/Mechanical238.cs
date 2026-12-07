using SharedWorldSpeedway;
using Foot238 = SpeedwayHandling.ReducedPlant236.BootFriction238;

namespace SpeedwayHandling;

internal static partial class Study191
{
    private sealed record MechanicalRow238(string Id, string Variant, double Mesh, double Accepted, bool Complete,
        string Stop, Dictionary<string, Error237> Errors, Response237[] Response, double BootImpulse, double BootWork,
        double FrontMinN, double RearMinN, string Digest);

    private static void Mechanics238(Lab38 lab, string output)
    {
        var g = Carrier234(lab);
        var window = Original229(lab, "recovery", "recovery-21").Trial.Window;
        var steering = new[] { "positive-steer-pair", "negative-countersteer", "held-reverse-steer", "held-reverse-opposed" };
        var bootCases = new[] { "established-powered-slide", "held-boot-load", "held-curve" };
        var paths = new[] { "held-straight", "80-kph-full-drive", "80-kph-closed-throttle", "standing-full-launch",
            "front-unload", "front-load-recovery", "120-kph-preparation" };
        var options = new[] { Boot238 with { Id = "airborne-leg", Boot = false },
            Boot238 with { Id = "normal-only", FootFriction = Foot238.NormalOnly },
            Boot238 with { Id = "longitudinal-only", FootFriction = Foot238.AlongOnly },
            Boot238 with { Id = "lateral-only", FootFriction = Foot238.AcrossOnly } };
        var all = new List<MechanicalRow238>();
        foreach (var id in steering.Concat(bootCases).Concat(paths))
        {
            var input = Case238(lab, id);
            var tape = input.Tape;
            double begin = tape.Seed.State.Time;
            var exact = Replay238(lab, g, input);
            var flight = exact.Motion.Flight;
            var digest = Digest46(lab, g, tape.Clock, exact);
            if (!SameMotion46(tape.Expected, digest)) throw new InvalidDataException("Matched C replay mismatch.");
            var profile = RecordC236(lab, g, flight, tape.Seed, window, 1).Profile;
            var rows = new List<object>();
            foreach (var variant in bootCases.Contains(id) ? Loads238.Concat(options) : Loads238)
            {
                var model = Plant238(lab, g, variant with { Diagnostics238 = true });
                var seed = model.Map(g, tape.Seed.State, input.Last);
                foreach (double mesh in Meshes238)
                {
                    var run = RunReduced236(lab, model, seed, tape.Seed.Distance, tape.Tape, mesh, begin + input.Seconds, null);
                    CheckReduced238(lab, model, run, tape.Seed.Distance, mesh, begin + input.Seconds, null);
                    var shared = Plant238(lab, g, variant with { SharedGeometry = true, Diagnostics238 = true });
                    CheckReduced238(lab, shared, run, tape.Seed.Distance, mesh, begin + input.Seconds, null);
                    var compare = Responses(profile, run.Motion, begin);
                    var cBoot = flight.Steps.Sum(x => (x.Forces.LeftFoot?.Force.Z ?? 0) * x.Plan.Duration);
                    var summary = new MechanicalRow238(id, variant.Id, mesh, run.End.Time - begin,
                        run.End.Time >= begin + input.Seconds - 1e-8, run.Stop, Errors(compare), AtCheck(compare, 0),
                        run.Motion.Sum(x => x.BootNormal * x.Step),
                        BootLoss(run), run.Motion.Select(x => x.FrontNormal).DefaultIfEmpty().Min(),
                        run.Motion.Select(x => x.RearNormal).DefaultIfEmpty().Min(), run.Digest);
                    all.Add(summary);
                    rows.Add(new { Row = summary, run.Initial, run.End, run.MinimumBoundary, run.MinimumGround, run.Energy,
                        CBootImpulse = cBoot, GeometryReplayEqual = true, Profile = mesh == .010 ? run.Motion : [] });
                }
            }
            var probes = (steering.Contains(id) || bootCases.Contains(id)) ? Probes238(lab, g, input, exact) : [];
            Save(Path.Combine(output, id + ".json.gz"), new { id, input.Seconds, Tape = tape, C = new { digest, flight.Stop, profile },
                Probes = probes, Results = rows }, true);
            Console.WriteLine($"{id}: {rows.Count} deterministic reduced matches with geometry parity");
        }
        var gates = Loads238.Select(v => new
        {
            v.Id,
            Straight = all.Where(x => x.Variant == v.Id && paths.Take(3).Contains(x.Id) && x.Mesh == .01)
                .All(x => x.Complete && x.Errors["Roll"].Maximum <= Math.PI / 36),
            Perturbation = all.Where(x => x.Variant == v.Id && steering.Take(2).Contains(x.Id) && x.Mesh == .01)
                .All(x => x.Complete && x.Errors["Roll"].Maximum <= Math.PI / 36),
            Recovery = all.Where(x => x.Variant == v.Id && steering.Skip(2).Contains(x.Id) && x.Mesh == .01)
                .All(x => x.Complete && x.Errors["Roll"].Maximum <= Math.PI / 36),
            Established = all.Where(x => x.Variant == v.Id && x.Id == bootCases[0])
                .All(x => x.Complete && x.Errors["Roll"].Maximum <= Math.PI / 36),
            HeldBootCurve = all.Where(x => x.Variant == v.Id && x.Id == bootCases[1] && x.Mesh == .01)
                .All(x => x.Complete && x.Errors["Roll"].Maximum <= Math.PI / 36)
        }).ToArray();
        Save(Path.Combine(output, "qualification.json"), new { Gates = gates, Results = all });

        static double BootLoss(ReducedRun236 run) => run.Energy.Boot238;
    }

    private static object[] Probes238(Lab38 lab, Geometry215 g, Mechanical237 input, CanonicalRun46 exact)
    {
        var rows = exact.Motion.Flight.Steps;
        var begin = input.Tape.Seed.State.Time;
        var immediate = lab.Engine(g).Step(input.Tape.Seed.State, input.Tape.Tape, .00010);
        var samples = new[] { immediate }.Concat(new[] { .020, .050, .100, .200, .500 }
            .Where(s => rows.Length > 0 && rows[^1].After.Time >= begin + s - 1e-8)
            .Select(s => rows.MinBy(r => Math.Abs(r.Before.Time - begin - s))!)).ToArray();
        var model = Plant238(lab, g, Boot238 with { Diagnostics238 = true });
        return samples.Select((step, index) =>
        {
            var root = step.Before;
            var prior = index == 0 ? input.Last : rows.LastOrDefault(x => x.After.Time <= root.Time + 1e-10)?.Forces;
            var s = model.Map(g, root, prior);
            var mechanicalProbe = index == 0 ? step : lab.Engine(g).Step(root, input.Tape.Tape, .00010);
            var c = mechanicalProbe.Forces;
            var r = model.Advance(s, input.Tape.Tape, .00010);
            var lhs = model.Probe238(r.Before);
            var rhs = model.Probe238(r.Before, (c.Front.Normal, c.Rear.Normal));
            // Replay R from the same initial state as C. Keep the naturally diverged
            // R coordinates for a second intervention, alongside the matched-state probe.
            var reducedRoot = model.Map(g, input.Tape.Seed.State, input.Last);
            var history = RunReduced236(lab, model, reducedRoot, input.Tape.Seed.Distance,
                input.Tape.Tape, .010, root.Time, null);
            var evolved = history.End.Time >= root.Time - 1e-8 ? history.End : (ReducedPlant236.State?)null;
            var applied = evolved is { } measured ? model.Advance(measured, input.Tape.Tape, .00010).Before : (ReducedPlant236.State?)null;
            var displaced = applied is { } own ? new
            {
                State = own, Baseline = model.Probe238(own),
                Substituted = model.Probe238(own, (c.Front.Normal, c.Rear.Normal)), PreviousMidpointForces = history.FinalForces
            } : null;
            var before = RollDynamics237.FromWorld(root.Pose.Yaw, root.Pose.Pitch, g.Motion(root).WorldRate);
            var after = mechanicalProbe.After;
            var euler = RollDynamics237.FromWorld(after.Pose.Yaw, after.Pose.Pitch, g.Motion(after).WorldRate);
            return (object)new { Time = root.Time - begin, BeforeActivation = root.Time < begin + ReactionSeconds216 - 1e-9,
                Root = root, Exact = new { Rates = before, RollAcceleration = (euler.Roll - before.Roll) / mechanicalProbe.Plan.Duration,
                    PitchAcceleration = (euler.Pitch - before.Pitch) / mechanicalProbe.Plan.Duration, Forces = c,
                    mechanicalProbe.RollPitchYawMoment, mechanicalProbe.RiderAcceleration, mechanicalProbe.AngularAcceleration },
                Mapped = s, Baseline = lhs, NormalOnlySubstitution = rhs, Evolved = displaced,
                Boot = c.LeftFoot is { } boot ? new { boot.Force, boot.Arm, Moment = boot.Arm.Cross(boot.Force) } : null };
        }).ToArray();
    }
}
