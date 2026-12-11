"""Summarize and verify the command-only Study 240 evidence package."""
import argparse
from collections import Counter
import gzip
import hashlib
import json
from pathlib import Path
import statistics
import math


def read(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8") as file:
            return json.load(file)
    return json.loads(path.read_text(encoding="utf-8"))


def dump(path, obj):
    path.write_text(json.dumps(obj, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")


def max_mean_inward(rows, duration):
    start = end = elapsed = impulse = best = 0
    values = [(x["Step"], x["Curvature"] * (x["Kph"] / 3.6)**2) for x in rows]
    for step, ay in values:
        end += 1
        elapsed += step
        impulse += step * ay
        while start < end and elapsed - values[start][0] >= duration:
            dt, old = values[start]
            elapsed -= dt
            impulse -= dt * old
            start += 1
        if elapsed >= duration - 1e-8:
            best = max(best, (impulse - max(0, elapsed - duration) * values[start][1]) / duration)
    return best


def summarize(root):
    baseline = read(root / "baseline" / "baseline.json")
    assert baseline["SuccessfulEquilibria"] == 31 and len(baseline["Replays"]) == 9 and len(baseline["Matched"]) == 6
    old70 = [x for x in baseline["Bands"] if x["Kph"] == 70]
    assert len(old70) == 4 and all(x["Stop"] == "R swept boundary clearance" for x in old70)
    interventions = read(root / "interventions" / "interventions.json")
    assert len(interventions) == 50
    for row in old70:
        pair = next(x for x in interventions if x["Id"] == row["tune"]["Id"] + "-fixed-6.5")
        assert pair["Digest"] == row["Digest"]
    treated = {}
    for row in interventions:
        if row["Id"].startswith("band-70"):
            arm = "-".join(row["Id"].split("-")[3:])
            treated.setdefault(arm, {"Rows": 0, "Complete": 0, "Qualified": 0})
            treated[arm]["Rows"] += 1
            treated[arm]["Complete"] += row["Score"]["Time"] is not None
            treated[arm]["Qualified"] += row["Qualified"]
    assert treated["fixed-6.5"]["Complete"] == 0 and treated["fixed-12"]["Qualified"] > 0
    stages = []
    for group in ("campaign", "frontier"):
        for path in sorted((root / group).glob("*.json")):
            trial = read(path)
            if "Rows" not in trial:
                continue
            rows = trial["Rows"]
            assert len({r["CommandDigest"] for r in rows}) == trial["Unique"]
            assert 50 <= trial["Unique"] <= 100
            passed = [r for r in rows if r["Qualified"]]
            stages.append({"Group": trial["Group"], "Unique": trial["Unique"], "Qualified": len(passed),
                           "BandKph": trial["Kph"], "Stops": dict(Counter(r["Stop"] for r in rows)),
                           "Best": passed[0] if passed else None,
                           "BestPeakKph": max((r["PeakStraight"] for r in passed), default=0),
                           "HighestDiagnosticPeakKph": max(r["PeakStraight"] for r in rows)})
    qualified = next(x for x in stages if x["Group"] == "target-75")
    assert qualified["Qualified"] and not next(x for x in stages if x["Group"] == "target-80")["Qualified"]
    race = read(root / "race" / "races.json")
    holds = read(root / "holdouts" / "holdouts.json")
    assert len(holds) >= 20
    paired = [r["Candidate"]["Circuit4"] - r["Control"]["Circuit4"] for r in holds
              if r["Candidate"]["Circuit4"] is not None and r["Control"]["Circuit4"] is not None]
    outcomes = {"Trials": len(holds), "CandidateFour": sum(r["Candidate"]["Circuit4"] is not None for r in holds),
                "ControlFour": sum(r["Control"]["Circuit4"] is not None for r in holds),
                "CandidateRecovery": sum(r["Candidate"]["Stop"] == "completed requested horizon" for r in holds),
                "ControlRecovery": sum(r["Control"]["Stop"] == "completed requested horizon" for r in holds),
                "PairedMedianSeconds": statistics.median(paired) if paired else None}
    wheelie = []
    for path in sorted((root / "wheelie").glob("*.gz")):
        d = read(path)
        exact = d["Exact"]
        comparison = [r for r in d["Cases"] if r["Terminal"] >= 1.8-1e-8]
        assert all(r["CommandOnly"] for r in d["Cases"])
        wheelie.append({"Mesh": d["Mesh"], "Completed": len(comparison), "Trials": len(d["Cases"]),
                       "ExactPeakGap": max(r["FrontGap"] for r in exact),
                       "StrictTime": d["Cases"][0]["Terminal"], "BoundedFullTime": d["Cases"][1]["Terminal"]})
    physical = []
    for relative in (
        "frontier/frontier-75-14.json.gz", "frontier/frontier-75-37.json.gz",
        "campaign/slide-09.json.gz", "race/winner-0.010.json.gz",
    ):
        d = read(root / relative)
        r = d["Receipt"]
        assert d["CommandOnly"] and r["Ground"] > 0 and r["Boundary"] >= .50
        first = d["Bends"][0]["Window"]
        bend = [s for s in d["Motion"] if first["Entry"] <= s["Station"] <= first["NextExit"]]
        physical.append({"Archive": relative, "Replay": r["Digest"], "LongestSlide": d["Row"]["Slide"]["Longest"],
                         "KphMin": d["Row"]["Score"]["MinimumBendKph"],
                         "PeakActualAy": max(s["Curvature"] * (s["Kph"]/3.6)**2 for s in bend),
                         "MaxOneSecondMeanAy": max_mean_inward(bend, 1),
                         "MaxTwoSecondMeanAy": max_mean_inward(bend, 2),
                         "BendMedianBodySlipDeg": statistics.median(abs(math.remainder(s["Heading"] - s["Direction"], 2*math.pi))*180/math.pi for s in bend),
                         "BendMedianRearSlipDeg": statistics.median(abs(s["RearSlipAngle"])*180/math.pi for s in bend)})
    return {"Interventions": treated, "Stages": stages, "Benchmarks": race["Benchmarks"], "RacingPolicy": race["Selected"],
            "FastestAt10Ms": race["FastestAt10Ms"], "IndependentRiders": race["IndependentRiders"],
            "Holdouts": outcomes, "Wheelie": wheelie, "Physical": physical}


def manifest(root):
    entries = {}
    for path in sorted(root.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            with path.open("rb") as file:
                checksum = hashlib.file_digest(file, "sha256").hexdigest()
            entries[path.relative_to(root).as_posix()] = {"Bytes": path.stat().st_size, "SHA256": checksum}
    return entries


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("data", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    root = args.data
    summary = summarize(root)
    if args.seal:
        dump(root / "analysis.json", summary)
        dump(root / "manifest.json", manifest(root))
    elif read(root / "analysis.json") != summary or read(root / "manifest.json") != manifest(root):
        raise SystemExit("Packaged Study 240 results differ from the sealed evidence")
    print(f"{len(summary['Stages'])} focused stages, {summary['Holdouts']['Trials']} holdouts, "
          f"{summary['Holdouts']['CandidateRecovery']} accepted recoveries")


if __name__ == "__main__":
    main()
