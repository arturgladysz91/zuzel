using System.Text.Json;
using StateR = SpeedwayHandling.ReducedPlant236.State;
using SharedWorldSpeedway;
using CoreSim.PhysicalSpace;
namespace SpeedwayHandling;

internal static partial class Study191
{
    private static void Study244(string checkout, string output, string[] args)
    {
        var lab = MakeLinkLab40(checkout);
        string Prior(string path) => Source46(lab, 242, path);
        string File243(string path) => Source46(lab, 241, path);
        string PathFor(string name) => Path.Combine(output, name);
        var (seed, _) = Seed240(lab, "standing");
        var root = seed with { Variant = Model241(seed.Variant, "M1") };
        var winner = ReadPlain214<Policy240>(Source46(lab, 240, "race/winner.json")) with { Proposals = 7 };
        var old = ReadPlain214<JsonElement>(File243("races.json")).EnumerateArray().ToArray();
        Policy240 Special(string id) => old.Single(x => x.GetProperty("key").GetString() == "M1-" + id)
            .GetProperty("Row").GetProperty("Policy").Deserialize<Policy240>(Json)! with
        { Proposals = 7 };
        var slide = Special("slide");
        var prior241 = ReadPlain214<Root240[]>(File243("sealed.json")).Select(h => h with { Variant = Model241(h.Variant, "M1", h.Variant.Game!.Grip) }).ToArray();
        var prior242 = ReadPlain214<Root240[]>(Prior("sealed.json"));
        Technique241 Technique(Recovery242 recovery) => new(4, -6, false, 1, false) { Recovery = recovery };
        if (args[0] == "freeze")
        {
            var cases = Enumerable.Range(0, 12).Select(i =>
            {
                double U(int radix) => Radical47(i + 1229, radix);
                double mass = (U(2) - .5) * 13, grip = 1 - .09 * U(29);
                var g = Carrier234(lab, mass);
                var v = Model241(root.Variant, "M1", grip);
                var plant = Plant238(lab, g, v);
                var source = root.Source;
                var road = Frame.Project(new((float)source.State.Center.X, (float)source.State.Center.Y));
                double along = (U(3) - .5) * 6;
                var grid = Frame.At(road.ReferenceMeters + along, road.OffsetMeters + (U(5) - .5) * 2.8);
                var rider = source.State.Rider + new Vec215((U(7) - .5) * .052, (U(11) - .5) * .040, (U(13) - .5) * .02);
                var s = g.Supported(source.State with { Rider = rider, Center = new(grid.Position.X, grid.Position.Y, source.State.Center.Z) },
                    Gravity216, UnifiedModel215.Stiffness);
                s = g.WithRates(s, new((U(17) - .5) * .042, 0, (U(19) - .5) * .028), default);
                var initial = plant.Map(g, s, null);
                var start = new Root240($"hold-{i:00}", new(s, source.Distance + along), initial, source.Distance + along, root.Anchor, [], v, mass);
                if (i < 8) return start;
                double until = initial.Time + (i < 10 ? 3.1 + .6 * U(23) : 1.15 + .45 * U(23));
                var prep = Technique(new() { Plan = Base243, Dynamic = Frozen244 });
                var warm = RunReduced236(lab, plant, initial, start.Station, [], .01, until, null, start.Anchor,
                    live240: (x, d, r, f, t) => Drive240(plant, g.Base.Mass, winner, [], x, d, r, f, t, null, prep));
                CheckReduced238(lab, plant, warm, start.Station, .01, until, null, start.Anchor);
                Save(PathFor($"prep-{i}.json.gz"), new { start, until, warm.Commands, warm.Digest, warm.End, warm.Stop, warm.Station, warm.MinimumBoundary, warm.MinimumGround }, true);
                return warm.Stop != "clock horizon" || warm.End.Velocity.Norm < .5 ? null :
                    start with { Source = new(plant.Footprint(warm.End), warm.Station), Initial = warm.End, Station = warm.Station, Prefix = warm.Commands };
            }).ToArray();
            if(cases.Any(x=>x is null)) throw new InvalidDataException("Failed preparation");
            Save(PathFor("sealed.json"), cases);
            Console.WriteLine($"prepared {cases.Count(x => x != null)} / 12");
            return;
        }


        var gate = Frame.Project(new((float)root.Initial.XY.X, (float)root.Initial.XY.Y));
        var pos = Frame.PhysicalPosition(gate);
        var strip = new Strip244(root.Initial.XY, gate.Heading, pos.WidthMeters, pos.InnerMeters);
        if (args[0] == "verify")
        {
            foreach (string file in Directory.GetFiles(output, "run-*.json.gz").Order())
            {
                var obj = Read199<JsonElement>(file);
                var h = obj.GetProperty("Root").Deserialize<Root240>(Json)!;
                var r = obj.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                var plant = Plant238(lab, Carrier234(lab, h.MassShift), r.Variant);
                plant.Strip = obj.GetProperty("Strip").Deserialize<Strip244>(Json);
                var tail = new Queue<object>();
                var check = RunReduced236(lab, plant, r.Initial, r.Station, r.Commands, r.Mesh, r.Until, r.Finish, r.Anchor,
                    observed240: step =>
                    {
                        if (!r.Stop.StartsWith("R ")) return;
                        var s=step.After;
                        var f=step.Forces;
                        if(tail.Count==50) tail.Dequeue();
                        tail.Enqueue(new {s.Time, s.Roll, s.RollRate, s.Pitch, s.Extra!.Value.PitchRate,
                            f.FrontN,f.RearN,s.FrontAirSeconds,f.Rotation!.FrontGap,f.Rotation.RearGap,
                            step.Before.Active.Bike.Drive, f.RearSlip});
                    });
                if (args.Length==2 && tail.Count>0)
                    Save(Path.Combine(args[1],"tail-"+Path.GetFileName(file)),tail,true);
                if (check.Digest != r.Digest || check.Stop != r.Stop || check.MinimumBoundary != r.Boundary ||
                    check.MinimumGround != r.Ground || check.End != obj.GetProperty("End").Deserialize<StateR>(Json) ||
                    check.Station != r.EndStation) throw new InvalidDataException(file);
                Console.WriteLine($"{Path.GetFileName(file)} {check.Digest}");
            }
            return;
        }

        void Archive(string name, Root240 h, ReducedPlant236 model, ReducedRun236 run, double until,
            double? finish, object config, object? report, bool trace)
        {
            var receipt = new Receipt239(h.Variant,h.Id,h.Source,h.Initial,h.Station,h.Anchor,.01,until,finish,
                run.Commands,run.Digest,run.Stop,run.Station,run.MinimumBoundary,run.MinimumGround);
            var samples = new List<Pulse244>();
            double ratio = lab.Fixture.Ratio, eff = Engine500Parameters.Default.Efficiency;
            var replay = RunReduced236(lab,model,h.Initial,h.Station,run.Commands,.01,until,finish,h.Anchor,
                posture239:true, observed240:x =>
                {
                    if (x.After.Time > run.End.Time + 1e-9) return;
                    var f = x.Forces;
                    double wheel = f.ClutchTorque * ratio * (f.ClutchTorque < 0 ? 1/eff : eff);
                    samples.Add(new(f.Rotation!.FrontGap, x.After.FrontAirSeconds, wheel));
                });
            if (replay.Digest != run.Digest || replay.Stop != run.Stop || replay.End != run.End ||
                replay.MinimumBoundary != run.MinimumBoundary || replay.MinimumGround != run.MinimumGround ||
                samples.Count != run.Motion.Length) throw new InvalidDataException(name);
            double distance = 0;
            Vec214 prev = h.Initial.XY;
            var points = replay.Motion.Select((m,i) =>
            {
                var next = new Vec214(m.X,m.Y);
                distance += (next-prev).Norm;
                prev = next;
                var a = samples[i];
                return new { m.Time, m.Station, distance, m.Step, m.Kph, m.Along, m.Drive, m.Rpm,
                    a.WheelNm, m.RearSlip, m.FrontNormal, m.RearNormal, a.Gap, a.Air,
                    m.RearFx, m.RearFy, m.Detail238!.RearCapacity, m.TyreWatts, m.Detail238.Resistance,
                    m.Roll, m.RollRate, m.Attitude239!.Pitch, m.Attitude239.PitchRate, riderX=m.Attitude239.Rider.X,
                    m.RearSlipAngle, m.Outward, m.Measurement.InnerMeters, m.Measurement.OuterMeters,
                    m.SweptOuter, m.Attitude239.SweepGround };
            }).ToArray();
            int[] targets = [10,20,40,60,80,90,100,110,120];
            var split = targets.Where(k => h.Initial.Velocity.Norm*3.6 < k).Select(k =>
            {
                var point = points.FirstOrDefault(x=>x.Kph>=k);
                return new { k, seconds=point?.Time-h.Initial.Time, meters=point?.distance };
            }).ToArray();
            var summary = new { run.Stop, split, peak=points.Max(x=>x.Kph), distance,
                full=points.Where(x=>x.Drive>=.999).Sum(x=>x.Step), maxAir=points.Max(x=>x.Air),
                gap=points.Max(x=>x.Gap), run.MinimumBoundary, run.MinimumGround };
            Save(PathFor($"run-{name}.json.gz"), new { Root=h, Receipt=receipt, model.Strip, run.End, config, report,
                run.Cost, run.Energy, summary, points=trace ? points : null },true);
            Console.WriteLine($"{name} {run.Stop} {run.End.Time:F2}s peak={summary.peak:F2} full={summary.full:F2} air={summary.maxAir:F2} " +
                string.Join(" ",split.Where(x=>x.seconds.HasValue).Select(x=>$"{x.k}:{x.seconds:F2}")));
        }

        if (args[0] == "potential")
        {
            var g = Carrier234(lab);
            var plant = Plant238(lab,g,root.Variant);
            plant.Strip = strip;
            Save(PathFor("plant.json"),new { lab.Fixture.Ratio, lab.Fixture.Release, g.Base.Radius, g.Base.Mass,
                g.Base.WheelInertia, g.Base.CrankInertia, setup=GameParameters241(Parameters238(lab,g), root.Variant.Game),
                RearWheelParameters.Default, Engine500.Curve });
            var technique = Technique(new() { Plan=Base243, Dynamic=Frozen244 });
            var reference = RunReduced236(lab,plant,root.Initial,root.Station,[],.01,7,null,root.Anchor,
                live240:(s,d,r,f,t)=>Drive240(plant,g.Base.Mass,winner,[],s,d,r,f,t,null,technique));
            Archive("lab-P0",root,plant,reference,7,null,winner,null,true);
            foreach (int k in new[]{0,40,60,80})
            {
                var h = root;
                if (k>0)
                {
                    var mark = reference.Motion.FirstOrDefault(x=>x.Kph>=k);
                    if (mark.Time<=0) break;
                    var prefix = reference.Commands.Where(x=>x.Requested < mark.Time-1e-9).ToArray();
                    var warm = RunReduced236(lab,plant,root.Initial,root.Station,prefix,.01,mark.Time,null,root.Anchor);
                    if (warm.Stop!="clock horizon") throw new InvalidDataException("rolling source");
                    h = root with { Id=$"lab-{k}", Initial=warm.End, Source=new(plant.Footprint(warm.End),warm.Station),
                        Station=warm.Station, Prefix=prefix };
                }
                var ctrl = Technique(new() { Plan=Base243, Dynamic=Frozen244 });
                var policy = winner with { Tune=winner.Tune with {StraightKph=150} };
                double until = h.Initial.Time + 10 - k/20d;
                var run = RunReduced236(lab,plant,h.Initial,h.Station,h.Prefix,.01,until,null,h.Anchor,
                    live240:(s,d,r,f,t)=>
                    {
                        var cmd = Drive240(plant,g.Base.Mass,policy,[],s,d,r,f,t,null,ctrl);
                        return cmd with { Bike=cmd.Bike with {Drive=1} };
                    });
                Archive($"lab-WOT-{k}",h,plant,run,until,null,policy,new { fixedDrive=1 },true);
            }
            return;
        }
        Root240 Split(string file, double until)
        {
            var obj = Read199<JsonElement>(file);
            var h = obj.GetProperty("Root").Deserialize<Root240>(Json)!;
            var r = obj.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
            var plant = Plant238(lab, Carrier234(lab, h.MassShift), h.Variant);
            var prefix = r.Commands.Where(c => c.Requested < until - 1e-8).ToArray();
            var warm = RunReduced236(lab, plant, r.Initial, r.Station, prefix, .01, until, null, r.Anchor);
            if (warm.Stop != "clock horizon" || warm.End.Next != prefix.Length - 1 || prefix[^1].Time <= warm.End.Time)
                throw new InvalidDataException($"Missing queued command at {until}");
            return h with { Source = new(plant.Footprint(warm.End), warm.Station), Initial = warm.End, Station = warm.Station, Prefix = prefix };
        }
        Plan244? Option(string id) => id switch
        {
            "A" => null, "spin" => new(0,0,true),
            "B" => new(1,0), "C" => new(2,0),
            "B1" => new(1,1), "B2" => new(1,2),
            "C1" => new(2,1), "C2" => new(2,2),
            "B2e" => new(1,2,StartArc:true), "C2e" => new(2,2,StartArc:true),
            _ => throw new ArgumentException(id)
        };

        void Track(string name, Root240 source, string id, Policy240 policy, int bends, bool trace, bool serial)
        {
            var control = new Recovery242 { Plan=Base243, Dynamic=Frozen244, DrivePlan=Option(id) };
            var timing = new Timing241();
            var race = Run240(lab,source,policy,[],bends,.01,trace,serial,policy==Special("75") ? 75:null,Technique(control),timing);
            var model = Plant238(lab,Carrier234(lab,source.MassShift),source.Variant);
            var windows = race.Windows.Select(w=>new { w, score=Summarize236(race.Run.Motion,source.Initial.Time,
                source.Station,source.Initial.XY,race.Run.MinimumBoundary,race.Run.MinimumGround,race.Run.Stop,w,5).Score }).ToArray();
            Archive(name,source,model,race.Run,race.Until,race.Destination,new { id,control.DrivePlan,policy },new
            {
                race.Row, race.LapSeconds, windows, race.Failure, race.ProcessCpu, timing,
                control.Fallbacks, control.Recoveries, control.BlendRejected,
                decisions=race.Decisions.Select(x=>new { x.Time,x.Station,x.TargetKph,x.DesiredAy,x.Request.Bike.Drive })
            },trace);
        }

        if (args[0]=="screen")
        {
            foreach (var id in args[1].Split(','))
            {
                var policy=winner;
                if(args[2]!="base") policy=policy with {Tune=winner.Tune with {StraightKph=int.Parse(args[2])}};
                Track($"screen-{id}-{args[2]}",root,id,policy,int.Parse(args[3]),true,false);
            }
            return;
        }

        if (args[0]=="regression")
        {
            string id = args[1];
            Track("band",root,id,Special("75"),1,true,true);
            Track("slide",root,id,slide,1,true,true);
            Track("transfer",Split(File243("track-M1-slide.json.gz"),6.08),id,slide,1,true,true);
            foreach (var h in ReadPlain214<Root240[]>(Source46(lab,243,"sealed.json")))
                Track("known-"+h.Id,h,id,winner,8,false,false);
            foreach (int i in new[]{12,23,34,35})
                Track($"dnf-{i}",i<24 ? prior241[i] : prior242[i-24],id,winner,8,false,false);
            return;
        }

        if(args[0]=="controlled")
        {
            var g=Carrier234(lab);
            var model=Plant238(lab,g,root.Variant);
            model.Strip=strip;
            var option=Option(args[1]);
            var ctrl=Technique(new() { Plan=Base243, Dynamic=Frozen244, DrivePlan=option });
            var policy=winner with { Tune=winner.Tune with { StraightKph=150 } };
            var run=RunReduced236(lab,model,root.Initial,root.Station,[],.01,8,null,root.Anchor,
                live240:(s,d,r,f,t)=>Drive240(model,g.Base.Mass,policy,[],s,d,r,f,t,null,ctrl));
            Archive("lab-controlled",root,model,run,8,null,new { policy,option },null,true);
            return;
        }

        if (args[0]=="coast")
        {
            // Fixed matched handover including any outstanding FIFO request.
            var file=PathFor($"run-screen-{args[1]}-100.json.gz");
            var h=Split(file,double.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture));
            var g=Carrier234(lab);
            var model=Plant238(lab,g,h.Variant);
            var policy=winner with { Tune=winner.Tune with { StraightKph=100 } };
            double until=h.Initial.Time+2.6;
            foreach (bool cut in new[]{false,true})
            {
                var ctrl=Technique(new() { Plan=Base243, Dynamic=Frozen244, DrivePlan=Option(args[1]) });
                var run=RunReduced236(lab,model,h.Initial,h.Station,h.Prefix,.01,until,null,h.Anchor,
                    live240:(s,d,r,f,t)=>
                    {
                        var cmd=Drive240(model,g.Base.Mass,policy,[],s,d,r,f,t,null,ctrl);
                        return cut ? cmd with { Bike=cmd.Bike with {Drive=0} } : cmd;
                    });
                Archive($"coast-{cut}",h,model,run,until,null,new { policy,cut,id=args[1] },null,true);
            }
            return;
        }

        if (args[0]=="race")
        {
            foreach (string id in new[]{"A",args[1]})
            {
                _=Run240(lab,root,winner,[],1,.01,false,technique:Technique(new() { Plan=Base243, Dynamic=Frozen244,DrivePlan=Option(id) }));
                Track("race-"+id,root,id,winner,8,false,true);
            }
            Track("fast",root,args[1],winner with { Tune=winner.Tune with {StraightKph=100} },8,false,true);
            return;
        }
        if (args[0]=="paired")
        {
            var policy=winner with { Tune=winner.Tune with {StraightKph=100} };
            foreach (var h in ReadPlain214<Root240[]>(PathFor("sealed.json")))
                foreach(string id in new[]{"A",args[1]})
                    Track(h.Id+"-"+id,h,id,policy,2,false,false);
            return;
        }

        if(args[0]=="edges")
        {
            foreach (string key in new[]{"screen-B2e-90","screen-B2e-100","screen-B2e-110","screen-B2e-120",
                "race-A","race-B2e","fast"})
            {
                var obj=Read199<JsonElement>(PathFor($"run-{key}.json.gz"));
                var h=obj.GetProperty("Root").Deserialize<Root240>(Json)!;
                var r=obj.GetProperty("Receipt").Deserialize<Receipt239>(Json)!;
                var model=Plant238(lab,Carrier234(lab,h.MassShift),r.Variant);
                var prev=model.Margins244(lab.Track,H36Footprint,r.Initial);
                var profile=new List<object>();
                double minimum=Math.Min(prev.Inner,prev.Outer);
                var run=RunReduced236(lab,model,r.Initial,r.Station,r.Commands,.01,r.Until,r.Finish,r.Anchor,
                    observed240:x=>
                    {
                        var next=model.Margins244(lab.Track,H36Footprint,x.After);
                        double travel=ReducedPlant236.Travel(x,model.Footprint(x.Before),model.Footprint(x.After)).Boundary;
                        double inner=RacingLineGeometry.SweptClearanceLowerBound(prev.Inner,next.Inner,travel);
                        double outer=RacingLineGeometry.SweptClearanceLowerBound(prev.Outer,next.Outer,travel);
                        minimum=Math.Min(minimum,Math.Min(inner,outer));
                        profile.Add(new { x.After.Time,inner,outer,x.Forces.EngineRpm,x.Forces.RearSlip,x.Forces.FrontN,
                            x.Forces.RearN,x.After.FrontAirSeconds,x.Forces.Rotation!.FrontGap,x.Before.Active.Bike.Drive,
                            x.Forces.Tangent,x.Forces.FxRear,x.Forces.TyreWatts });
                        prev=next;
                    });
                if (r.Digest!=run.Digest || minimum!=r.Boundary) throw new InvalidDataException(key);
                Save(PathFor("edges-"+key+".json.gz"),profile,true);
            }
            return;
        }
        throw new ArgumentException(args[0]);
    }

    private sealed record Pulse244(double Gap,double Air,double WheelNm);
    private static readonly Plan243 Frozen244 = new(Final243,1,0,2,.25,.35,ReleaseLead:.25,Traction:true);
}
