"""Summarize measured force, energy, convergence and racing evidence for Study #232."""
import argparse
import gzip
import hashlib
import json
import math
import shutil
import statistics
from pathlib import Path
from verify219 import regression


def load(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8-sig") as stream:
            return json.load(stream)
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, data):
    path.write_text(json.dumps(data, indent=2, allow_nan=False) + "\n", encoding="utf-8", newline="\n")


def braking_windows(root, cases):
    """Measure sustained changes between accepted endpoints at least 60 ms apart."""
    mass = load(root / "protocol.json")["Geometry"]["Mass"]
    summary = {}
    for row in cases:
        key = f'{row["Model"]}-{row["Scenario"]}-{row["Input"]}'
        probe = load(root / "pulses" / (key + ".json.gz"))
        start = probe["Archive"]["Seed"]["State"]["Time"] + .05
        states = [r["After"] for r in probe["Accepted"] if r["After"]["Time"] >= start - 1e-10]
        ts = [state["Time"] for state in states]
        speeds = [math.hypot(s["Momentum"]["X"], s["Momentum"]["Y"]) / mass for s in states]
        j = 0
        best = None
        for i, t in enumerate(ts):
            while j < len(ts) and ts[j] < t + .06 - 1e-10:
                j += 1
            if j == len(ts):
                break
            a = (speeds[j] - speeds[i]) / (ts[j] - t)
            if best is None or a < best["Along"]:
                best = {"Case": key, "Along": a, "FromSecondsAfterActivation": t - start, "Duration": ts[j] - t}
        summary.setdefault(row["Model"], []).append(best)
    return {model: {"MostNegative": min(rows, key=lambda r: r["Along"]),
                    "CasesAtOrAboveBand": {str(k): sum(r["Along"] <= -k for r in rows) for k in (4, 6, 8, 10)}}
            for model, rows in summary.items()}


def make_summary(root):
    matrix = load(root / "mechanics.json")
    delta = load(root / "convergence.json")
    sustained = braking_windows(root, matrix)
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
                  "AtLeastDecelerationFor60ms": sustained[model],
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
            reviews = [d for path in (root / "racing" / model).glob("*-commands.json.gz") for d in load(path)["Decisions"]]
            result["ControllerForecastWork"] = {
                "Reviews": len(reviews), "MedianStepsPerReview": statistics.median(d["ForecastSteps"] for d in reviews),
                "MaxStepsPerReview": max(d["ForecastSteps"] for d in reviews),
                "RecoveryReviews": sum(d["RecoveryAttempts"] > 0 for d in reviews),
                "MedianParallelReviewMs": statistics.median(d["Milliseconds"] for d in reviews),
            }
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
    matrix = load(root / "mechanics.json")
    assert len(matrix) == 440 and all(r["ActiveSeconds"] >= .15 and r["MaxForceUtilization"] <= 1 + 1e-8 for r in matrix)
    assert len(load(root / "sensitivity.json")) == 72
    assert len(load(root / "convergence.json")) == 40
    assert len(list((root / "pulses").glob("*.json.gz"))) == 552
    racing = load(root / "racing.json")
    assert len(racing) == 120
    for row in racing:
        assert row["Exact"]
        model = row["Model"]["Name"]
        trace = load(root / "racing" / model / (row["Plan"]["Id"] + "-commands.json.gz"))
        assert trace["Exact"] and same(trace["Tape"]["Expected"], row["Digest"])
        if row["Metrics"]["Completed"]:
            assert row["Metrics"]["Boundary"] >= .5 and row["Metrics"]["Ground"] > 0
    high = load(root / "speed.json")
    assert len(high) == 90
    for row in high:
        trace = load(root / "speed" / row["Model"] / (row["Plan"]["Id"] + "-commands.json.gz"))
        assert row["Exact"] and trace["Exact"] and same(trace["Tape"]["Expected"], row["Digest"])
        if row["Metrics"]["Completed"]:
            assert row["Metrics"]["Boundary"] >= .5 and row["Metrics"]["Ground"] > 0
    runtime = load(root / "runtime.json")
    assert runtime["Workers"] == 1 and runtime["PhysicalReactionSeconds"] == .05
    a, a_race, e, e_race = runtime["Results"]
    for reference, reduced in ((a, a_race), (e, e_race)):
        assert reference["Exact"] and reduced["Exact"] and same(reference["Digest"], reduced["Digest"])
    b_runtime = load(root / "runtime-B.json")
    assert b_runtime["Workers"] == 1 and b_runtime["PhysicalReactionSeconds"] == .05
    pair_a, pair_a_race, b, b_race = b_runtime["Results"]
    assert same(pair_a["Digest"], a["Digest"]) and same(pair_a_race["Digest"], a_race["Digest"])
    assert all(r["Exact"] for r in b_runtime["Results"]) and same(b["Digest"], b_race["Digest"])
    holdout = load(root / "held-results.json")
    assert len(holdout["Results"]) == 4
    for case in holdout["Results"]:
        trace = load(root / (case["Name"] + ".json.gz"))
        assert case["Exact"] and trace["ArchivedCommands"] == 0 and trace["Case"] == case
    supplemental = {}
    for model in ("B", "E"):
        directory = root / "held-comparisons" / model
        comparison = load(directory / "held-results.json")
        freeze = load(directory / "held-freeze.json")
        assert comparison["Model"] == freeze["Model"]
        assert comparison["Starts"] == freeze["Starts"] == holdout["Starts"]
        assert len(comparison["Results"]) == 4
        for case in comparison["Results"]:
            trace = load(directory / (case["Name"] + ".json.gz"))
            assert case["Exact"] and trace["ArchivedCommands"] == 0 and trace["Case"] == case
            assert same(trace["Tape"]["Expected"], case["Digest"])
        supplemental[model] = sum(case["Four"] for case in comparison["Results"])
    command_only = load(root / "held-command-only.json")
    assert len(command_only) == 12 and len({(r["Name"], r["Case"]) for r in command_only}) == 12
    assert all(r["CommandOnly"] and same(r["Expected"], r["Actual"]) for r in command_only)
    parent, parent_failed = regression(root / "regression" / "base-matched.trx.gz")
    current, current_failed = regression(root / "regression" / "game-matched.trx.gz")
    assert parent_failed == current_failed and len(current_failed) == 10
    assert all("Box2D construction forbidden" in text for text in current_failed.values())
    assert current["passed"] == parent["passed"] + 10 and current["total"] == parent["total"] + 10
    return {"Mechanics": 440, "Sensitivity": 72, "Convergence": 40, "Racing": len(racing), "HighSpeed": len(high),
            "Regression": current,
            "HeldCompleted": sum(r["Four"] for r in holdout["Results"]), "MatchedHoldoutCompletion": supplemental,
            "ReferenceReplays": len(refs["Results"])}


def compact_holdout(root, source):
    results = load(source / "held-results.json")
    model = results["Model"]["Name"].removesuffix("-race")
    if model not in {"B", "E"}:
        raise ValueError(f"Unexpected supplemental model {model}")
    output = root / "held-comparisons" / model
    output.mkdir(parents=True, exist_ok=True)
    for name in ("held-results.json", "held-freeze.json"):
        shutil.copyfile(source / name, output / name)
    for case in results["Results"]:
        name = case["Name"] + ".json.gz"
        trace = load(source / name)
        # Complete command and schedule histories reproduce the omitted repeated full states.
        trace.pop("AcceptedStates")
        encoded = json.dumps(trace, ensure_ascii=False, separators=(",", ":"), allow_nan=False).encode("utf-8")
        (output / name).write_bytes(gzip.compress(encoded, compresslevel=6, mtime=0))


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
    parser.add_argument("--compact-holdout", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    if args.compact_holdout:
        compact_holdout(args.root, args.compact_holdout)
    elif args.summarize:
        write(args.root / "summary.json", make_summary(args.root))
    else:
        print(json.dumps(verify(args.root), indent=2))
        hashes = manifest(args.root)
        if args.seal:
            write(args.root / "manifest.json", hashes)
        else:
            assert hashes == load(args.root / "manifest.json")
