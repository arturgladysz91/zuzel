using System.Numerics;
using SharedWorldSpeedway;

namespace SpeedwayHandling;

internal static partial class Study191
{
    // Bridge the shared-clock observation and arbitration first. Native dynamics do not expose
    // the spatial roll, pitch, suspension and rider momenta the learned policy needs.
    private sealed record NativeRider234(int Id, Vector2 Position, Vector2 Velocity, double Heading, double Spin);
    private sealed record NativeFrame234(double Time, NativeRider234[] Riders, double Energy, Vector2 Momentum,
        long ContactManifolds, long SolvedPoints, string Arbitration);
    private sealed record NativeRun234(string Name, NativeFrame234[] Frames);
    private static void Native234(Lab38 lab, string output, string libraryPath)
    {
        var policy = ReadLibrary234(libraryPath);
        var pair = Scenarios.E().Riders;
        var one = Integrate("isolated", [pair[0]]);
        var hit = Integrate("contact", pair);
        var reversed = Integrate("contact-reversed-order", pair.Reverse().ToArray());
        var controls = new[] { true, false }.Select(avoidance =>
        {
            var scenario = Scenarios.B(avoidance);
            using var world = new WorldRunner(scenario.Riders);
            var results = world.Run(scenario.Name, .01, scenario.DurationSeconds);
            return new { Avoidance = avoidance, results.Work, results.Contacts };
        }).ToArray();
        Save(Path.Combine(output, "native.json.gz"), new { Base234, LibraryExamples = policy.Verified,
            Cases = new[] { one, hit, reversed }, PairDeterministic = one.Frames.Length > 0 && Hash46(hit.Frames) == Hash46(reversed.Frames),
            NativeAvoidanceControl = controls, Promoted = false,
            Missing = new[] { "Roll", "Pitch", "RiderMomentum", "Spatial suspension/contact state",
                "Validated contact impulse transfer to the spatial generalized coordinates" } }, true);

        NativeRun234 Integrate(string name, RiderSpec[] requested)
        {
            var specs = requested.OrderBy(x => x.Profile.Id).ToArray();
            using var native = new ContactAdapter(specs, Frame, new WorldParameters());
            var work = new WorldWork();
            const int count = 80;
            const float dt = .0025f;
            var rows = new NativeFrame234[count + 1];
            for (int k = 0; k <= count; k++)
            {
                if (k > 0) native.Step(dt, 4);
                var views = specs.Select((spec, i) =>
                {
                    var q = native.Read(i);
                    var road = Frame.Project(q.Position);
                    return new RiderView(spec.Profile.Id, q.Position, q.Velocity, q.Heading, q.Spin, road,
                        road.ReferenceMeters, 0, RiderActivity.Racing, 0, spec.TargetOffsetMeters, 0);
                }).ToArray();
                var riders = views.Select(v => new NativeRider234(v.Id, v.Position, v.Velocity, v.Heading, v.AngularVelocity)).ToArray();
                var momentum = Vector2.Zero;
                double energy = 0;
                for (int j = 0; j < riders.Length; j++)
                {
                    momentum += native.Masses[j] * riders[j].Velocity;
                    energy += .5 * native.Masses[j] * riders[j].Velocity.LengthSquared() +
                        .5 * native.Inertias[j] * riders[j].Spin * riders[j].Spin;
                }
                if (k > 0) native.ReadContacts(views, work, (_, _, _, _) => { }, (_, _) => { }, time: k * (double)dt, step: dt);
                rows[k] = new(k * (double)dt, riders, energy, momentum, work.ContactManifolds, work.SolvedPoints,
                    "abstain: spatial observation and impulse transfer are unavailable");
            }
            return new(name, rows);
        }
    }
}
