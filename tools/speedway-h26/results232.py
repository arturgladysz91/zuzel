"""Summarize measured force, energy, convergence and racing evidence for Study #232."""
import argparse
import gzip
import hashlib
import json
import statistics
from pathlib import Path


def load(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8-sig") as stream:
            return json.load(stream)
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, data):
    path.write_text(json.dumps(data, indent=2, allow_nan=False) + "\n", encoding="utf-8", newline="\n")


def make_summary(root):
    matrix = load(root / "mechanics.json")
    delta = load(root / "convergence.json")
    rows = {}
    for model in "ABCDE":
        raw = [r for r in matrix if r["Model"] == model]
        valid = [r for r in raw if r["ActiveSeconds"] >= .15 and r["Along"] is not None]
        groups = {}
        for scenario in ("straight-80", "straight-90", "straight-100", "straight-110", "straight-120", "straight-130",
                         "initiation", "slide", "mid-slide", "late-slide", "exit"):
            cases = [r for r in valid if r["Scenario"] == scenario]
            groups[scenario] = {r["Input"]: {k: r[k] for k in ("StartKph", "Along", "Inward", "PositiveRearSeconds",
                                                               "SoilLossJ", "ShearLossJ", "PoweredSlideDecelerationSeconds")}
                                for r in cases}
        comparisons = {(r["Scenario"], r["Input"]): r for r in valid}
        paired = [(comparisons[(r["Scenario"], r["Input"])], r)
                  for r in delta if r["Model"] == model and r["Along"] is not None and
                  (r["Scenario"], r["Input"]) in comparisons and r["ActiveSeconds"] >= .15]
        speed = [r["Along"] for r in valid]
        result = {"Attempts": len(raw), "Valid": len(valid), "MedianAlong": statistics.median(speed),
                  "MinAlong": min(speed), "MaxAlong": max(speed),
                  "AtLeastDecelerationBand": {str(k): sum(x <= -k for x in speed) for k in (4, 6, 8, 10)},
                  "LargestAbsEnergyResidualJ": max(abs(r["ResidualJ"]) for r in raw),
                  "LargestUtilization": max(r["MaxForceUtilization"] for r in raw),
                  "LargestPairedMeshDifferenceAlong": max((abs(a["Along"] - b["Along"]) for a, b in paired), default=None),
                  "PowerByDrive": {str(d): sum(r["PoweredSlideDecelerationSeconds"] for r in valid if r["Drive"] == d)
                                   for d in sorted({r["Drive"] for r in valid})}, "Scenarios": groups}
        race_path = root / f"racing-{model}.json"
        if race_path.exists():
            raced = load(race_path)
            successful = [r for r in raced if r["Metrics"]["Completed"] and r["Exact"]]
            pairs = [r for r in successful if r["Second"] and r["Second"]["Completed"]]
            result["Racing"] = {"Attempts": len(raced), "Complete": len(successful), "Pairs": len(pairs),
                                "Highest": max(successful, key=lambda x: x["Metrics"]["PeakKph"] or 0, default=None),
                                "Fastest": min(successful, key=lambda x: x["Metrics"]["Seconds"], default=None),
                                "PairsAbove100": sum(min(r["Metrics"]["PeakKph"], r["Second"]["PeakKph"]) >= 100 for r in pairs),
                                "HighestDiagnostic": max(raced, key=lambda x: x["Metrics"]["PeakKph"] or 0)}
        rows[model] = result
    return rows


def verify(root):
    def same(a, b):
        return all(a[k] == b[k] for k in ("Schedule", "States", "Dynamics", "End", "Steps"))

    refs = load(root / "references.json")
    assert refs["NativeWorlds"] == 0 and len(refs["Results"]) == 6
    assert all(r["CommandOnly"] and same(r["Expected"], r["Actual"]) for r in refs["Results"])
    release = next(r["Release"] for r in refs["Results"] if r["Release"])
    assert abs(release["Kph"] - 98.90) < .02 and abs(release["Station"] - 428.046) < .01
    protocol = load(root / "protocol.json")
    assert protocol["NativeWorlds"] == 0 and protocol["PhysicalReactionSeconds"] == .05
    assert len(load(root / "mechanics.json")) == 440
    assert len(load(root / "sensitivity.json")) == 72
    assert len(load(root / "convergence.json")) == 40
    assert len(list((root / "pulses").glob("*.json.gz"))) == 552
    for row in load(root / "racing.json"):
        assert row["Exact"]
        model = row["Model"]["Name"]
        trace = load(root / "racing" / model / (row["Plan"]["Id"] + "-commands.json.gz"))
        assert trace["Exact"] and same(trace["Tape"]["Expected"], row["Digest"])
        if row["Metrics"]["Completed"]:
            assert row["Metrics"]["Boundary"] >= .5 and row["Metrics"]["Ground"] > 0
    runtime = load(root / "runtime.json")
    assert runtime["Workers"] == 1 and runtime["PhysicalReactionSeconds"] == .05
    stock, reduced = runtime["Results"][:2]
    assert stock["Exact"] and reduced["Exact"] and same(stock["Digest"], reduced["Digest"])
    holdout = load(root / "held-results.json")
    assert len(holdout["Results"]) == 4
    for case in holdout["Results"]:
        trace = load(root / (case["Name"] + ".json.gz"))
        assert case["Exact"] and trace["ArchivedCommands"] == 0 and trace["Case"] == case
    return {"Mechanics": 440, "Sensitivity": 72, "Convergence": 40, "Racing": len(load(root / "racing.json")),
            "HeldCompleted": sum(r["Four"] for r in holdout["Results"]), "ReferenceReplays": len(refs["Results"])}


def manifest(root):
    result = {}
    for path in sorted(root.rglob("*")):
        if not path.is_file() or path.name == "manifest.json":
            continue
        with path.open("rb") as stream:
            result[path.relative_to(root).as_posix()] = {"Bytes": path.stat().st_size,
                                                       "SHA256": hashlib.file_digest(stream, "sha256").hexdigest()}
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--summarize", action="store_true")
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    if args.summarize:
        write(args.root / "summary.json", make_summary(args.root))
    else:
        print(json.dumps(verify(args.root), indent=2))
        hashes = manifest(args.root)
        if args.seal:
            write(args.root / "manifest.json", hashes)
        else:
            assert hashes == load(args.root / "manifest.json")
