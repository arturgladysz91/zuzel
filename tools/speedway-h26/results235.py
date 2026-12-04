"""Verify the sealed Study 235 archives and summarize measured effects."""
import argparse
from collections import Counter
import gzip
import hashlib
import json
from pathlib import Path
from statistics import mean
import xml.etree.ElementTree as ET


def read(path):
    opener = gzip.open if path.suffix == ".gz" else open
    with opener(path, "rt", encoding="utf-8-sig") as file:
        return json.load(file)


def write(path, data):
    path.write_text(json.dumps(data, indent=2, allow_nan=False) + "\n", encoding="utf-8")


def manifest(root):
    hashes = {}
    for path in sorted(root.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            with path.open("rb") as file:
                hashes[path.relative_to(root).as_posix()] = hashlib.file_digest(file, "sha256").hexdigest()
    return hashes


def check_tape(tape):
    assert tape["Clock"]["StepTicks"] == 2_500_000_000
    seed = tape["Seed"]["State"]
    commands = tape["Tape"]
    assert seed["Next"] <= len(commands)
    assert all(a["Requested"] < b["Requested"] for a, b in zip(commands, commands[1:]))
    assert all(abs(q["Time"] - q["Requested"] - .05) < 1e-8 for q in commands if q["Requested"] >= seed["Time"])
    digest = tape["Expected"]
    assert digest["Boundary"] >= .5 and digest["Ground"] > 0
    assert digest["Steps"] == len(tape["Schedule"])
    return digest


def verify(root):
    causal = root / "causal"
    fork = read(causal / "fork.json")
    controls = {}
    for row in fork["Controls"]:
        data = read(causal / "controls" / (row["Id"] + ".json.gz"))
        assert row["Exact"] and data["CommandOnly"] and row["Seed"] == fork["Root"]
        assert row["Activated"]["Time"] == row["Request"]["Time"]
        assert row["Activated"]["Command"] == row["Request"]["Command"]
        assert row["Pending"] == fork["Pending"] and row["Last"] == fork["PriorForces"]
        expected = check_tape(data["Tape"])
        replayed = row["digest"]
        assert replayed == data["digest"]
        for field in ("Schedule", "States", "Dynamics", "Steps", "End", "Boundary", "Ground"):
            assert expected[field] == replayed[field]
        assert max(abs(p["Residual"]) for p in data["PitchIntegrals"]) < 1e-8
        assert max(abs(p["FrontBalanceError"]) for p in data["Profile"]) < 1e-6
        controls[row["Id"]] = data["Tape"]["Expected"]["Dynamics"]
    assert len(controls) == 5

    probes = {}
    for name, count in (("factorial", 9), ("intermediate", 60), ("envelope", 60)):
        folder = causal / name
        rows = read(folder / "results.json")["Results"]
        assert len(rows) == count == len({row["Id"] for row in rows})
        for row in rows:
            archive = read(folder / (row["Id"] + ".json.gz"))
            assert archive["Result"] == row and archive["CommandOnly"] and row["Exact"]
            assert archive["Tape"]["Seed"] == row["Seed"]
            check_tape(archive["Tape"])
            if row["Activated"]:
                assert row["Activated"]["Command"] == row["Command"]
        probes[name] = rows

    names = ("Drive", "Steering", "Forward")
    fields = ("MeanLoad", "MeanReserve", "MeanYawMoment", "MeanRollMoment", "MeanCurvature", "InwardRadians")
    effects = {}
    for offset, horizon in enumerate((.25, .50)):
        groups = [row["Intervals"][offset] for row in probes["factorial"][:8]]
        design = {label: mask for label, mask in zip(names, (4, 2, 1))}
        design.update({"Drive x Steering": 6, "Drive x Forward": 5, "Steering x Forward": 3, "All three": 7})
        effects[str(horizon)] = {
            label: {metric: 2 * mean(row[metric] * (-1) ** (mask.bit_count() - (i & mask).bit_count())
                                    for i, row in enumerate(groups))
                    for metric in fields} for label, mask in design.items()
        }

    envelope = {}
    for name in (90, 100, 105, 110, 115, 120):
        reached = read(causal / "envelope" / f"root-{name}.json")
        rows = [r for r in probes["envelope"] if r["Band"] == name]
        responses = []
        for i in range(0, len(rows), 2):
            lo, hi = rows[i:i + 2]
            assert lo["Seed"] == hi["Seed"] and lo["Sign"] == -1 and hi["Sign"] == 1
            if all(x["Intervals"][0]["Reached"] for x in (lo, hi)):
                responses.append({k: hi["Intervals"][0][k] - lo["Intervals"][0][k] for k in fields})
        envelope[str(name)] = {
            "ReachedKph": reached["Kph"], "DistanceToEntry": reached["BendRemaining"],
            "RootFrontNormal": reached["Last"]["Front"]["Normal"],
            "RootRearLongitudinalSlip": reached["Last"]["RearSlip"],
            "RetainedHalfSecond": sum(r["Intervals"][1]["Reached"] for r in rows),
            "InwardQuarterSecond": sum(r["Intervals"][0]["Reached"] and r["Intervals"][0]["InwardRadians"] >= .01 for r in rows),
            "PairedQuarterSecondResponses": responses,
        }

    sporting = {}
    paths = [(name, root / "sport" / (name + ".json"), root / "sport" / name) for name in
             ("posture", "technique", "continuation")] + [(name, root / name / "results.json", root / name) for name in
                                                           ("early", "recourse", "trim")]
    for name, result_path, folder in paths:
        data = read(result_path)
        rows = data["Trials"]
        assert data["Total"] == 60 and data["Unique"] == len(rows) == len({row["Id"] for row in rows})
        for row in rows:
            archive = read(folder / (row["Id"] + ".json.gz"))
            assert archive.get("Trial", archive.get("Row")) == row and archive["CommandOnly"] and row["Exact"]
            check_tape(archive["Tape"])
            time = [s["Time"] for s in archive["Profile"]]
            assert all(a < b for a, b in zip(time, time[1:]))
        metrics = [(r, r.get("First", r.get("Metrics"))) for r in rows]
        complete = [(r, m) for r, m in metrics if m["Completed"]]
        maximum = max(metrics, key=lambda x: x[1]["PeakKph"] or 0)
        fastest = min(complete, key=lambda x: x[1]["Seconds"], default=None)
        fastest_peak = max(complete, key=lambda x: x[1]["PeakKph"] or 0, default=None)
        shadow = [s for row in rows for s in row.get("Shadow") or []]
        sporting[name] = {
            "Attempts": data["Total"], "Unique": data["Unique"], "Complete": len(complete),
            "TwoComplete": sum((r.get("Second") or {}).get("Completed", False) for r in rows),
            "QualifiedAbove105": sum((m["PeakKph"] or 0) > 105 for r, m in complete),
            "QualifiedAbove110": sum((m["PeakKph"] or 0) > 110 for r, m in complete),
            "HighestObserved": {"Id": maximum[0]["Id"], "Metrics": maximum[1]},
            "Fastest": None if fastest is None else {"Id": fastest[0]["Id"], "Metrics": fastest[1]},
            "HighestQualified": None if fastest_peak is None else {"Id": fastest_peak[0]["Id"], "Metrics": fastest_peak[1]},
            "LongestOutside": max(r["Corridor"]["LongestMeters"] for r in rows),
            "Reaches": {str(h): sum(i["Reached"] for r in rows for i in r["Horizons"] if i["Horizon"] == h)
                        for h in (.25, .50, 1, 2)},
            "Stops": dict(Counter(r.get("Stop", m["Stop"]) for r, m in metrics)),
            "DirectAfterRefusals": len(shadow),
            "DirectAfterRefusalsPassed": sum(s["Stop"] == "verified interval" for s in shadow),
        }
    review = read(root / "regression" / "baseline" / "baselines.json")
    assert len(review["rows"]) == 26 and all(r["Exact"] and r["CommandOnly"] for r in review["rows"])
    trx = ET.parse(root / "regression" / "model.trx")
    reg = Counter(x.attrib["outcome"] for x in trx.findall(".//{*}UnitTestResult"))
    assert reg == {"Passed": 68, "Failed": 10}
    return {"Controls": controls, "FactorialEffects": effects, "Envelope": envelope, "Sporting": sporting,
            "Regression": {"ExactBaselineReplays": len(review["rows"]), "Model": dict(reg)}}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    measured = verify(args.root)
    if args.seal:
        write(args.root / "analysis.json", measured)
        write(args.root / "manifest.json", manifest(args.root))
    else:
        assert read(args.root / "analysis.json") == measured
        assert read(args.root / "manifest.json") == manifest(args.root)
    print(json.dumps({k: {m: v[m] for m in ("Unique", "Complete", "QualifiedAbove105", "QualifiedAbove110")}
                      for k, v in measured["Sporting"].items()}, indent=2))
