"""Check paired H61-A evidence and render the three figures. Standard library only."""
import gzip
import hashlib
import json
from collections import Counter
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


old, new = (tests(s, "model") for s in ("speedway241", "speedway242"))
assert old <= new and sum((new-old).values()) == 2 and all(k[1]=="Passed" for k in new-old)
assert tests("speedway241", "native-control") == tests("speedway242", "native-control")
verified = dict(line.split(": ") for line in (base/"regression/replays.txt").read_text().splitlines())
assert len(verified) == 78
known = read("../speedway241/sealed.json")
blind = read("sealed.json")
for i in range(8,12):
    prep = read(f"prep-{i}.json.gz")
    assert prep["End"] == blind[i]["Initial"] and prep["Commands"] == blind[i]["Prefix"]
    assert prep["Stop"] == "clock horizon"
records = read("representative.json") + read("blind.json.gz") + read("known.json.gz") + read("known-30.json.gz")
assert {f'run-{r["key"]}.json.gz' for r in records} == verified.keys()
for row in records:
    name = f'run-{row["key"]}.json.gz'
    run = read(name)
    receipt, root = run["Receipt"], run["Root"]
    assert verified[name] == receipt["Digest"] == row["Row"]["Digest"]
    assert receipt["Ground"] > 0 and receipt["Boundary"] >= .50
    assert all(abs(c["Time"]-c["Requested"]-.05) < 1e-8 for c in receipt["Commands"])
    assert receipt["Commands"][:len(root["Prefix"])] == root["Prefix"]
    if row["full"]:
        assert all(w["marker"] is not None for w in row["windows"])
        if row["bends"] == 8:
            assert all(row["LapSeconds"])
    if root["Id"].startswith(("new-", "blind-")):
        orig = (known if root["Id"].startswith("new-") else blind)[int(root["Id"][-2:])]
        for key in ["Initial", "MassShift", "Station", "Anchor", "Prefix"]:
            assert root[key] == orig[key]
        assert root["Variant"]["Game"]["Grip"] == orig["Variant"]["Game"]["Grip"]
assert records[0]["Row"]["Digest"] == read("../speedway241/optimized.json")[1]["Row"]["Digest"]
contact = read("contact.json")["steps"]
assert max(x["FrontGap"] for x in contact)>0 and contact[-1]["FrontN"]>0
assert all(x["FrontN"] or x["FyFront"]==0 for x in contact)

# Group output by condition, preserving DNF and the complete trajectory requirement.
prior = read("../speedway241/transfer.json.gz")[2::3]
current = read("known-30.json.gz")
pairs = read("blind.json.gz")
groups = [(prior,current), (pairs[::2],pairs[1::2])]
summary = []
for k,(a,b) in enumerate(groups):
    n = 16 if k==0 else 8
    for label,lo,hi in [("standing",0,n),("rolling",n,len(b))]:
        for model,rows in [("M6",a),("H61-A",b)]:
            part = rows[lo:hi]
            summary.append(dict(set=["known","blind"][k],start=label,model=model,n=len(part),
                full=sum(r["full"] for r in part), stable=sum(r["stable"] for r in part),
                misses=sum(r["Cost"]["Live240"]["Misses"] for r in part),
                stops=Counter(r["Row"]["Stop"] for r in part)))
emit("summary.json",json.dumps(summary,indent=2)+"\n")

blue, red = "#006c68", "#ad4934"
def start(title):
    return ['<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="420" viewBox="0 0 1000 420">',
            '<rect width="1000" height="420" fill="#fafbfc"/><g font-family="Segoe UI, sans-serif" fill="#18374a" font-size="16">',
            f'<text x="44" y="40" font-size="24">{title}</text>',
            f'<text x="780" y="40" fill="{red}">M6</text><text x="855" y="40" fill="{blue}">H61-A</text>']


def finish(name, svg):
    emit(name+".svg","\n".join(svg+["</g></svg>"])+"\n")


def plot(name, title, traces, xmax, ymax, field):
    svg = start(title)
    for i in range(6):
        y = 350-55*i
        svg.append(f'<path d="M75 {y}h880" stroke="#d7e0e6"/><text x="30" y="{y+5}">{ymax*i/5:g}</text>')
    for i in range(8):
        svg.append(f'<text x="{70+125*i}" y="385">{xmax*i/7:g} s</text>')
    for trace, color, width in zip(traces,[red,blue],[5,2.4]):
        points=" ".join(f'{75+875*x["Time"]/xmax:.1f},{350-275*field(x)/ymax:.2f}'
                        for x in trace if x["Time"]<=xmax)
        svg.append(f'<polyline points="{points}" stroke="{color}" stroke-width="{width}" fill="none"/>')
    finish(name,svg)


plot("recovery","02   /   Odległość środka od zewnętrznej granicy (m)",
     [read("loss-02.json.gz")["Motion"], read("run-known-30-02.json.gz")["Motion"]],
     7,12,lambda x:x["Measurement"]["OuterMeters"])
plot("speed","Prędkość od startu zatrzymanego (km/h)",
     [read(f"profile-{key}.json.gz")[::3] for key in ("M6","final-10")],
     77,100,lambda x:x["Kph"])
svg=start("Pełne ukończenia   /   te same warunki w parach")
for j,label in enumerate(["Znane · start","Znane · rolling","Nowe · start","Nowe · rolling"]):
    y=82+j*79
    svg.append(f'<text x="40" y="{y+23}">{label}</text>')
    for i,color in enumerate([red,blue]):
        r=summary[2*j+i]
        width=670*r["full"]/r["n"]
        svg.append(f'<rect x="205" y="{y+i*24}" width="{width}" height="17" fill="{color}"/>')
        svg.append(f'<text x="{216+width}" y="{y+i*24+14}">{r["full"]}/{r["n"]}</text>')
finish("transfer",svg)
emit("SHA256SUMS","".join(f"{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(base).as_posix()}\n"
    for p in sorted(base.rglob("*"),key=lambda p:p.as_posix()) if p.is_file() and p.name!="SHA256SUMS"))
print("Verified",len(verified),"replays and",sum(new.values()),"MODEL outcomes.")
