"""Audit published H60-A evidence using the Python standard library."""
from collections import Counter
import gzip
import hashlib
import json
import math
from pathlib import Path
from statistics import median
import sys
import xml.etree.ElementTree as ET

base = Path(sys.argv[1])
def read(name):
    p = base / name
    return json.loads(gzip.decompress(p.read_bytes()) if p.suffix == ".gz" else p.read_bytes())

def tests(path):
    results = ET.parse(base / path).findall(".//{*}UnitTestResult")
    return Counter((x.attrib["testName"], x.attrib["outcome"], x.findtext(".//{*}Message")) for x in results)

old = tests("../speedway240/regression/model.trx")
new = tests("regression/model.trx")
assert old <= new and sum((new-old).values()) == 2
assert tests("regression/native-control.trx") == tests("../speedway240/regression/native-control.trx")
assert all(k[1]=="Passed" for k in tests("regression/unrestricted.trx"))
verified = dict(line.split(": ") for line in (base/"regression/replays.txt").read_text().splitlines())
assert set(verified) == {p.name for p in base.glob("track-*.json.gz")}
for name, digest in verified.items():
    data = read(name)
    receipt = data["Receipt"]
    assert receipt["Digest"] == digest
    assert receipt["Ground"] > 0 and receipt["Boundary"] >= .50
    for cmd in receipt["Commands"]:
        assert abs(cmd["Time"] - cmd["Requested"] - .05) < 1e-8
    for x in data.get("Motion") or []:
        f = x["Detail238"]
        assert abs(f["RiderPower"]) <= 350.00001
        assert f["BootDissipation"] >= -1e-8 and x["BootNormal"] <= 700.00001
        assert math.hypot(f["BootForce"]["X"], f["BootForce"]["Y"]) <= .32*x["BootNormal"]+1e-7
        for axle in ("Front","Rear"):
            assert math.hypot(x[axle+"Fx"],x[axle+"Fy"]) <= f[axle+"Capacity"] + 1e-6

races = read("races.json")
profile = read("optimized.json")
for a,b in zip(profile[:4], races[4:7]+[races[10]]):
    assert a["Row"]["Digest"] == b["Row"]["Digest"] and a["full"]
assert races[1]["Row"]["Digest"] == read("../speedway240/race/winner-0.010.json.gz")["Row"]["Digest"]
hold = read("transfer.json.gz")
assert len(hold)==72 and len(read("sealed.json"))==24
for index, h in enumerate(read("sealed.json")):
    group = hold[3*index:3*index+3]
    assert all(x["key"].startswith(h["Id"]) for x in group)
    if index >= 16:
        prep = read(f"prep-{index}.json.gz")
        assert prep["End"] == h["Initial"] and prep["Commands"] == h["Prefix"] and prep["Stop"] == "clock horizon"
    for row in group:
        root = read("track-"+row["key"]+".json.gz")["Root"]
        for key in ["Initial","Station","MassShift","Prefix","Anchor"]:
            assert root[key]==h[key]
        assert root["Variant"]["Game"]["Grip"]==h["Variant"]["Game"]["Grip"]

def summarize(rows):
    times=[x["Row"]["Circuit4"] for x in rows if x["full"]]
    return dict(n=len(rows),stable=sum(x["stable"] for x in rows),full=len(times),
                time=[min(times),median(times),max(times)] if times else None,
                stops=Counter(x["Row"]["Stop"] for x in rows),misses=sum(x["Cost"]["Live240"]["Misses"] for x in rows))
summary={arm: [summarize(hold[j:48:3]),summarize(hold[j+48::3])] for j,arm in enumerate(["frozen","control","effective"])}
comparisons=[]
for x in races + profile:
    c=x["Cost"]
    s=x["timing"]["Seconds"]
    calls=x["timing"]["Calls"]
    comparisons.append(dict(key=x["key"],completed=x["full"],steps=c["Steps"],
        stepUs=c["PlantWall"]*1e6/c["Steps"],forecastsPerDecision=(calls["delayForecast"]+calls["proposalForecast"])/c["Reviews"],
        candidates=calls["candidate"],candidateUs=s["proposalForecast"]*1e6/calls["proposalForecast"],
        balanceUs=s["balance"]*1e6/calls["balance"]))
out=dict(transfer=summary,costs=comparisons,replayed=len(verified),inherited=sum(old.values()))
print(json.dumps(summary))

# Speed traces and matched outcomes. No smoothing or extrapolation across refusals.
svg=['<svg xmlns="http://www.w3.org/2000/svg" width="1040" height="630" viewBox="0 0 1040 630">',
     '<rect width="1040" height="630" fill="#f6f8fa"/>',
     '<g font-family="Segoe UI, sans-serif" fill="#16293a" font-size="16">']
def label(x,y,t,size=16):
    svg.append(f'<text x="{x}" y="{y}" font-size="{size}">{t}</text>')
def rect(x,y,w,h,color):
    svg.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{color}"/>')
label(50,42,"H60-A   /   M1 with launch feedback   ·   10 ms",25)
label(50,79,"Speed (km/h)     •     shaded regions mark the eight bends")
run=read("track-M1-race-1-10.json.gz")
trace=run["Motion"]
for w in run["Windows"]:
    t,u=[next(x["Time"] for x in trace if x["Station"]>=w[k]) for k in ("Entry","NextExit")]
    rect(80+t*12.7,100,(u-t)*12.7,180,"#dbe6ef")
for v in [0,30,60,90]:
    rect(80,280-2*v,912,1,"#b5c5ce")
    label(45,285-2*v,v)
points=" ".join(f'{80+12.7*x["Time"]:.1f},{280-x["Kph"]*2:.1f}' for x in trace[::4])
svg.append(f'<polyline points="{points}" stroke="#006d68" stroke-width="2.6" fill="none"/>')
for t in range(0,71,10):
    label(78+t*12.7,305,str(t)+" s")
label(50,360,"Transfer   /   16 standing + 8 rolling",22)
for j,title in enumerate(["Frozen H59-A","Launch feedback","Feedback + M1"]):
    y=397+j*58
    label(50,y+16,title)
    for k,row in enumerate(hold[j::3]):
        rect(242+k*29+(12 if k>=16 else 0),y,25,24,"#00796c" if row["full"] else "#d89429" if row["stable"] else "#ac4159")
    label(960,y+17,str(sum(x["full"] for x in hold[j::3]))+"/24")
for x,c,t in [(50,"#00796c","All recoveries"),(310,"#d89429","Reached 30 km/h, then DNF"),(680,"#ac4159","DNF below 30 km/h")]:
    rect(x,574,18,18,c)
    label(x+28,589,t)
svg.append("</g></svg>")
def audit(path, value):
    if "--write" in sys.argv:
        (base/path).write_bytes(value.encode())
    else:
        assert (base/path).read_text(encoding="utf-8")==value, path
audit("analysis.json",json.dumps(out,indent=2)+"\n")
audit("comparison.svg","\n".join(svg)+"\n")
audit("SHA256SUMS","".join(f"{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(base).as_posix()}\n"
    for p in sorted(base.rglob("*"),key=lambda p:p.as_posix()) if p.is_file() and p.name!="SHA256SUMS"))
