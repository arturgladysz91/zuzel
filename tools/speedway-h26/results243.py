"""Check paired H62-A evidence and render the three figures. Standard library only."""
import gzip
import hashlib
import json
from collections import Counter
import math
from statistics import mean
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

base = Path(sys.argv[1])


def read(name):
    p = base / name
    return json.loads(gzip.decompress(p.read_bytes()) if p.suffix == ".gz" else p.read_bytes())


def emit(name, content):
    path = base / name
    if "--write" in sys.argv:
        path.write_bytes(content.encode("utf-8"))
    else:
        assert path.read_text(encoding="utf-8") == content, name


def tests(study, name):
    trx = ET.parse(base.parent / study / "regression" / (name+".trx"))
    return Counter((x.attrib["testName"], x.attrib["outcome"], x.findtext(".//{*}Message"))
                   for x in trx.findall(".//{*}UnitTestResult"))


old, new = (tests(s, "model") for s in ("speedway242", "speedway243"))
assert old <= new and sum((new-old).values()) == 2 and all(k[1]=="Passed" for k in new-old)
assert tests("speedway242", "native-control") == tests("speedway243", "native-control")
verified = dict(line.split(": ") for line in (base/"regression/replays.txt").read_text().splitlines())
known = read("known.json.gz")
pairs = read("paired.json.gz")
final = read("final.json")
sealed = read("sealed.json")
assert len(sealed) == 12 and len(known) == 36 and len(pairs) == 24
for i in range(8,12):
    prep = read(f"prep-{i}.json.gz")
    assert prep["End"] == sealed[i]["Initial"] and prep["Commands"] == sealed[i]["Prefix"]
    assert prep["Stop"] == "clock horizon"
records = known + pairs + final
def archive(key):
    return read(f"run-{key}.json.gz")


assert len(verified) == 74
for name, digest in verified.items():
    run = read(name)
    receipt, root = run["Receipt"], run["Root"]
    assert receipt["Digest"] == digest and receipt["Mesh"] == .01
    assert receipt["Ground"] > 0 and receipt["Boundary"] >= .50
    assert all(abs(c["Time"]-c["Requested"]-.05) < 1e-8 for c in receipt["Commands"])
    assert receipt["Commands"][:len(root["Prefix"])] == root["Prefix"]
for row in records:
    assert verified[f'run-{row["key"]}.json.gz'] == row["Row"]["Digest"]
    if row["full"]:
        assert all(w["marker"] is not None for w in row["windows"])
        if row["bends"] == 8:
            assert all(row["LapSeconds"])
for i,r in enumerate(pairs):
    assert archive(r["key"])["Root"] == sealed[i//2]
for k in ["corner-0","corner-10"]:
    h = archive(k)["Root"]
    assert h == archive("corner--1")["Root"]
    assert len(h["Prefix"]) == h["Initial"]["Next"] + 1
assert archive("slide")["Root"] == read("../speedway242/run-slide.json.gz")["Root"]
assert final[3]["Row"]["Slide"]["Longest"] > 3.51

old1 = read("../speedway242/known-30.json.gz")
old2 = read("../speedway242/blind.json.gz")[1::2]
for x,y in zip(old1+old2,known,strict=True):
    assert read('../speedway242/run-'+x['key']+'.json.gz')['Root'] == archive(y['key'])['Root']
summary = []
for k, (a,b) in enumerate([(old1,known[:24]),(old2,known[24:]),(pairs[::2],pairs[1::2])]):
    n = 16 if k==0 else 8
    for label,lo,hi in [("standing",0,n),("rolling",n,len(b))]:
        for model,rows in [("H61-A",a),("H62-A",b)]:
            part = rows[lo:hi]
            summary.append(dict(study=241+k,start=label,model=model,n=len(part),
                full=sum(r["full"] for r in part), at30=sum(r["stable"] for r in part),
                settled=sum(r["settled"] is not None for r in part) if "settled" in part[0] else None,
                endStable=sum(r["lastStable"] for r in part) if "lastStable" in part[0] else None,
                misses=sum(r["Cost"]["Live240"]["Misses"] for r in part),
                stops=Counter(r["Row"]["Stop"] for r in part)))
emit("summary.json",json.dumps(summary,indent=2)+"\n")

diagnostics = []
for key, target in [("launch",40),("low",50),("high",75),("exit",85)]:
    first = archive("drive-"+key+"-0")["Root"]
    for i in [0,10]:
        run = archive(f"drive-{key}-{i}")
        assert first == run["Root"] and run["Receipt"]["Stop"]=="clock horizon"
        s = first["Initial"]
        xy = s["XY"]
        distance = 0
        reached = None
        for x in run["Motion"]:
            distance += math.hypot(x["X"]-xy["X"],x["Y"]-xy["Y"])
            xy = x
            if reached is None and x["Kph"]>=target:
                reached = [x["Time"]-s["Time"],distance]
        f = run["frames"]
        row = dict(key=key,id=i,startKph=math.hypot(*s["Velocity"].values())*3.6,
            endKph=x["Kph"],seconds=x["Time"]-s["Time"],meters=distance,target=target,
            targetTimeDistance=reached,ground=run["Receipt"]["Ground"],boundary=run["Receipt"]["Boundary"],
            full=sum(y["Step"] for y in run["Motion"] if y["Drive"]>=.999))
        for field in ("Drive","torque","RearSlip","EngineRpm","FrontN","RearN","FrontGap","FrontAirSeconds"):
            values = [y[field] for y in f]
            row[field] = [min(values),mean(values),max(values)]
        diagnostics.append(row)
emit("acceleration.json",json.dumps(diagnostics,indent=2)+"\n")

contact = read("contact.json")["steps"]
assert max(x["FrontGap"] for x in contact)>0 and contact[-1]["FrontN"]>0
assert all(x["FrontN"] or x["FyFront"]==0 for x in contact)
w = final[2]["windows"][0]["w"]
motion = archive("slide")["Motion"]
segment, longest = [], []
for s in motion:
    s["beta"] = abs(math.remainder(s["Heading"]-s["Direction"],math.tau))
    s["alpha"] = abs(s["RearSlipAngle"])
    if (w["Entry"] <= s["Station"] <= w["NextExit"] and s["Drive"] >= .30
        and s["Curvature"]*(s["Kph"]/3.6)**2 >= 1.5 and s["beta"]>=.07 and s["alpha"]>=.09 and s["RearSlip"]>=.05):
        segment.append(s)
        if len(segment)>len(longest):
            longest = segment
    else:
        segment = []
seconds = sum(s["Step"] for s in longest)
assert abs(seconds-final[2]["Row"]["Slide"]["Longest"])<1e-7
slide = dict(start=longest[0]["Time"]-longest[0]["Step"],end=longest[-1]["Time"],
             tyreJ=sum(s["Step"]*s["TyreWatts"] for s in longest))
for field in ("Drive","beta","alpha","RearSlip","Kph","RearNormal","BootNormal"):
    values = [s[field] for s in longest]
    slide[field] = [min(values),mean(values),max(values)]
emit("sustained.json",json.dumps(slide,indent=2)+"\n")

blue, red = "#006c68", "#ad4934"


def figure(name, title, labels, panels):
    svg = ['<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="630" viewBox="0 0 1000 630">',
           '<rect width="1000" height="630" fill="#fafbfc"/><g font-family="Segoe UI, sans-serif" fill="#18374a" font-size="15">',
           f'<text x="34" y="35" font-size="23">{title}</text>']
    for i, label in enumerate(labels):
        svg.append(f'<text x="{735+i*120}" y="35" fill="{[red,blue][i]}">{label}</text>')
    for i,(caption,series,low,high,t0,t1) in enumerate(panels):
        top=82+i*185
        def tx(t):
            return 82+870*(t-t0)/(t1-t0)

        def ty(v):
            return top+112*(high-v)/(high-low)

        svg.append(f'<text x="34" y="{top-12}" font-weight="600">{caption}</text>')
        if name=="slide":
            svg.append(f'<rect x="{tx(slide["start"])}" y="{top}" width="{tx(slide["end"])-tx(slide["start"])}" height="112" fill="#d2eddf"/>')
        for v in [low,(low+high)/2,high]:
            svg.append(f'<path d="M82 {ty(v)}h870" stroke="#cfdae2"/><text x="70" text-anchor="end" y="{ty(v)+5}">{v:g}</text>')
        for j in range(6):
            t=t0+(t1-t0)*j/5
            svg.append(f'<text x="{tx(t)}" y="{top+134}" text-anchor="middle">{t:g} s</text>')
        for line,color in zip(series,[red,blue] if len(series)>1 else [blue]):
            points=" ".join(f"{tx(t):.1f},{ty(v):.2f}" for t,v in line if t0<=t<=t1)
            svg.append(f'<polyline points="{points}" stroke="{color}" stroke-width="2.2" fill="none"/>')
    emit(name+".svg","\n".join(svg+["</g></svg>"])+"\n")


def traces(rows, field, origin=0):
    return [[(x["Time"]-origin,x[field]) for x in part] for part in rows]


balance = [read(f"profile-fresh-11-{i}.json.gz") for i in [0,10]]
support = [read("failure-slide.json.gz")["frames"],read("profile-slide.json.gz")]
figure("balance","Równowaga po przejęciu i kontakt przedniego koła",["H61-A","H62-A"],[
    ("Przejęcie 11  /  prędkość przechyłu (rad/s)",traces(balance,"RollRate"),-1.5,3,.6,3.1),
    ("Przejęcie 11  /  rzeczywisty skręt (rad)",traces(balance,"Steer"),-.7,.7,.6,3.1),
    ("Próba ślizgu  /  nacisk przodu (N)",traces(support,"FrontN"),0,1500,3.2,4.2)])
drive = [archive(f"drive-high-{i}")["frames"] for i in [0,10]]
figure("drive","Prosta od 61,23 km/h  /  czas od przejęcia",["H61-A","H62-A"],[
    ("Prędkość (km/h)",traces(drive,"kph",4.64),60,84,0,1.3),
    ("Drive",traces(drive,"Drive",4.64),0,1,0,1.3),
    ("Moment na kole (Nm)",traces(drive,"torque",4.64),-100,400,0,1.3)])
figure("slide","H62-A  /  zielone pole oznacza ciągłe 4,23 s ślizgu",["Yaw – ruch","Kąt tyłu"],[
    ("Wartość bezwzględna kąta (rad)",[traces([motion],k)[0] for k in ["beta","alpha"]],0,.4,6,14.5),
    ("Drive",traces([motion],"Drive"),0,1,6,14.5),
    ("Poślizg wzdłużny tyłu",traces([motion],"RearSlip"),-.2,.6,6,14.5)])
emit("SHA256SUMS","".join(f"{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(base).as_posix()}\n"
    for p in sorted(base.rglob("*"),key=lambda p:p.as_posix()) if p.is_file() and p.name!="SHA256SUMS"))
print("Verified",len(verified),"replays and",sum(new.values()),"MODEL outcomes.")
