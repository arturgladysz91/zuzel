"""Recompute H63-A aggregates, check paired roots and accepted motion receipts."""
from collections import Counter
import gzip
import hashlib
import json
import math
from pathlib import Path
from statistics import mean, median
import sys
import xml.etree.ElementTree as ET

base = Path(sys.argv[1])
write = "--write" in sys.argv
def read(p):
    data = p.read_bytes()
    return json.loads(gzip.decompress(data) if p.suffix == ".gz" else data)

def emit(name, data):
    path = base / name
    data = data if isinstance(data, str) else json.dumps(data, indent=2, allow_nan=False)+"\n"
    if write:
        path.write_bytes(data.encode())
    else:
        assert data.encode() == path.read_bytes(), name

def run(name):
    return read(base / f"run-{name}.json.gz")

def stats(xs):
    return [min(xs),mean(xs),max(xs)]

def profile(p):
    streak = longest = 0
    for x in p:
        streak = streak+x["Step"] if x["Drive"] >= .999 else 0
        longest = max(longest,streak)
    return dict(seconds=sum(x["Step"] for x in p), peak=max(x["Kph"] for x in p),
                full=sum(x["Step"] for x in p if x["Drive"]>=.999), longest=longest,
                positiveFull=sum(x["Step"] for x in p if x["Drive"]>=.999 and x["Along"]>0),
                unsupported=sum(x["Step"] for x in p if x["FrontNormal"]<=0),
                maxAir=max(x["Air"] for x in p), gapMM=1000*max(0,max(x["Gap"] for x in p)),
                tyreJ=sum(x["TyreWatts"]*x["Step"] for x in p),
                **{k:stats([x[k] for x in p]) for k in ("Rpm","WheelNm","Drive","FrontNormal",
                   "RearNormal","RearSlip","RearFx","Along","Resistance","RearSlipAngle","Roll","InnerMeters")})

def laboratory(name):
    r = run(name)
    p = r["points"]
    v = r["Root"]["Initial"]["Velocity"]
    result = dict(start=3.6*math.hypot(v["X"],v["Y"]), stop=r["summary"]["Stop"], distance=p[-1]["distance"],
                  overall=profile(p), thresholds={})
    for x in r["summary"]["split"]:
        if x["seconds"] is not None:
            result["thresholds"][x["k"]] = dict(**x, **{"interval":profile([y for y in p if y["distance"]<=x["meters"]])})
    return result

def straight(k):
    name = f"screen-B2e-{k}"
    r = run(name)
    edges = read(base / f"edges-{name}.json.gz")
    p = r["points"]
    assert [x["Time"] for x in p] == [x["Time"] for x in edges]
    start = r["Root"]["Station"]
    result = []
    for window in r["report"]["windows"]:
        w, score = window["w"],window["score"]
        ids = [i for i,x in enumerate(p) if start<=x["Station"]<w["Entry"]]
        samples = [p[i] for i in ids]
        peak = max(samples,key=lambda x:x["Kph"])
        origin = p[ids[0]-1]["distance"] if ids[0] else 0
        result.append(dict(start=start, entry=w["Entry"], speedAtEntry=score["EntryKph"],
                           preparation=score["PrincipalReleaseStation"], exit=score["ExitKph"], plus22=score["Plus22Kph"],
                           slipFrom20=mean(x["RearSlip"] for x in samples if x["Kph"]>=20),
                           toPeak=peak["distance"]-origin, path=samples[-1]["distance"]-origin,
                           inner=min(edges[i]["inner"] for i in ids), outer=min(edges[i]["outer"] for i in ids),
                           ground=min(x["SweepGround"] for x in samples), **profile(samples)))
        start = w["NextExit"]
    return result

plant = read(base / "plant.json")
# Invert the observed load sensitivity to avoid rounding the axle dimensions.
probe = run("lab-controlled")["points"]
def reference(x):
    setup = plant["setup"]
    n = x["RearNormal"]
    return n*(x["RearCapacity"]/(n*setup["Friction"]))**(1/setup["LoadExponent"])
rear_reference = reference(probe[0])
assert all(abs(reference(x)-rear_reference)<1e-6 for x in probe if x["RearNormal"]>150)
# Conditional M6 tyre map. No imposed slip is used in the trajectories.
def tyre(load, u, side, slip):
    rear = plant["Default"]
    ref = rear_reference
    cap = plant["setup"]["Friction"]*load*max(.12,load/ref)**(-plant["setup"]["LoadExponent"])
    rel = cap*(plant["Radius"]**2/plant["WheelInertia"]+1/plant["Mass"])*rear["MinimumContactRelaxationSeconds"]
    v = math.hypot(u,rear["LowSpeedMetersPerSecond"])
    width = math.hypot(rear["LongitudinalSlipStiffnessRatio"]*v,rel)
    z = slip*v/width
    fx = cap*z/math.sqrt(1+z*z+side*side)
    return dict(N=load,u=u,sideNormalized=side,slip=slip,deltaV=slip*v,cap=cap,Fx=fx,
                contactNm=fx*plant["Radius"],slipWatts=fx*slip*v)

lab = {p.name[4:-8]:laboratory(p.name[4:-8]) for p in sorted(base.glob("run-lab-*.json.gz"))}
coast={}
for cut in ("False","True"):
    r=run("coast-"+cut)
    coast[cut]=[dict(start=a,end=b,**profile([x for x in r["points"] if a<=x["Station"]<b]))
                for a,b in [(635.5,650),(650,663),(663,672.55),(672.55,689)]]
assert run("coast-False")["Root"]==run("coast-True")["Root"]
emit("propulsion.json",dict(lab=lab, coast=coast,
     traction=[tyre(n,u,s,d) for n,u,s in [(800,10,0),(1200,10,0),(1200,25,0),(1200,25,1)]
               for d in (.16,.3,.5,1)]))

def rows():
    for path in sorted(base.glob("run-*.json.gz")):
        r = read(path)
        key = path.name[4:-8]
        h,c = r["Root"], r["Receipt"]
        assert c["Initial"]==h["Initial"] and c["Commands"][:len(h["Prefix"])]==h["Prefix"], key
        assert c["Boundary"]>=.5 and c["Ground"]>0 and r["summary"]["maxAir"]<=.18
        assert all(abs(x["Time"]-x["Requested"]-.05)<1e-8 for x in c["Commands"])
        assert c["Mesh"]==.01
        row = (r["report"] or {}).get("Row",{})
        yield key,dict(**r["summary"],digest=c["Digest"],end=c["EndStation"],time=r["End"]["Time"]-h["Initial"]["Time"],
                      lap4=row.get("Circuit4"),slide=row.get("Slide"),cost=r["Cost"],
                      windows=[{k:w["score"][k] for k in ("PeakKph","EntryKph","MinimumBendKph","ExitKph","Plus22Kph")}
                               for w in (r["report"] or {}).get("windows",[])])
summary = dict(rows())
pairs = read(base/"sealed.json")
assert len(pairs)==12
for i,h in enumerate(pairs):
    key = f"hold-{i:02}"
    assert run(key+"-A")["Root"]==run(key+"-B2e")["Root"]==h
    if i>=8:
        warm = read(base/f"prep-{i}.json.gz")
        assert warm["End"]==h["Initial"] and warm["Commands"]==h["Prefix"] and warm["Stop"]=="clock horizon"

for i,h in enumerate(read(base.parent/"speedway243/sealed.json")):
    assert run(f"known-fresh-{i:02}")["Root"]==h
assert summary["race-A"]["digest"]==read(base.parent/"speedway243/final.json")[0]["Row"]["Digest"]
assert summary["slide"]["digest"]==read(base.parent/"speedway243/final.json")[2]["Row"]["Digest"]
assert summary["transfer"]["digest"]==read(base.parent/"speedway243/final.json")[-1]["Row"]["Digest"]
emit("trials.json",summary)
def group(keys):
    data = [summary[k] for k in keys]
    full = [x for x in data if x["Stop"].startswith("completed")]
    times = [x["lap4"] or x["time"] for x in full]
    return dict(n=len(data), complete=len(full), stops=dict(Counter(x["Stop"] for x in data)),
                timeRange=[min(times),median(times),max(times)], minBoundary=min(x["MinimumBoundary"] for x in data),
                minGround=min(x["MinimumGround"] for x in data), misses=sum(x["cost"]["Live240"]["Misses"] for x in data))
groups = {prefix:group([k for k in summary if k.startswith(prefix)]) for prefix in ("known","dnf")}
for id_ in ("A","B2e"):
    keys = [f"hold-{i:02}-{id_}" for i in range(12)]
    groups[id_]=group(keys)
    groups[id_]["medianStanding"]={k:median(next(x["seconds"] for x in summary[key]["split"] if x["k"]==k)
                                           for key in keys[:8]) for k in (40,60,80)}
    groups[id_]["medianWindows"]=[{field:median(summary[key]["windows"][j][field] for key in keys)
                                   for field in ("PeakKph","EntryKph")} for j in (0,1)]
def race(key):
    rows = read(base/f"edges-{key}.json.gz")
    longest = streak = positive = 0
    start = run(key)["Root"]["Initial"]["Time"]
    for row in rows:
        dt = row["Time"]-start
        start = row["Time"]
        full = row["Drive"] >= .999
        streak = streak+dt if full else 0
        longest = max(longest,streak)
        if full and row["Tangent"]>0:
            positive += dt
    return dict(longest=longest, positiveFull=positive, minInner=min(x["inner"] for x in rows),
                minOuter=min(x["outer"] for x in rows), bothUnloaded=sum(x["FrontN"]==x["RearN"]==0 for x in rows))
emit("gates.json",dict(groups=groups,races={k:race(k) for k in ("race-A","race-B2e","fast")},straights={k:straight(k) for k in (90,100,110,120)},
     maxDecision=max(x["cost"]["MaximumMs"] for x in summary.values())))


def tests(folder, suite):
    results = ET.parse(folder / "regression" / (suite+".trx"))
    return Counter((x.attrib["testName"],x.attrib["outcome"],x.findtext(".//{*}Message"))
                   for x in results.findall(".//{*}UnitTestResult"))

previous=base.parent/"speedway243"
old,new=tests(previous,"model"),tests(base,"model")
assert old<=new and sum((new-old).values())==3 and all(k[1]=="Passed" for k in new-old)
assert tests(previous,"native-control")==tests(base,"native-control")
coverage=read(base/"regression/coverage.json")
assert not any(coverage[key] for key in ("Missing","Extra","UnintendedDuplicates"))
replayed = dict(x.split() for x in (base/"regression/replays.txt").read_text().splitlines())
assert replayed=={f"run-{key}.json.gz":r["digest"] for key,r in summary.items()}
emit("SHA256SUMS","".join(f"{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(base).as_posix()}\n"
    for p in sorted(base.rglob("*"),key=lambda p:p.as_posix()) if p.is_file() and p.name!="SHA256SUMS"))
print(f"{len(summary)} receipts, 12 paired roots, {sum(new.values())} MODEL outcomes verified")
