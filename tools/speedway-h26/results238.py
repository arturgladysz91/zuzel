"""Verify Study 238's sealed evidence and summarize its measured gates."""
import argparse
from collections import Counter
import gzip
import json
from pathlib import Path
import xml.etree.ElementTree as ET

from results237 import load, same_c, seal, store


def regression(path):
    with gzip.open(path) as raw:
        rows = ET.parse(raw).findall(".//{*}UnitTestResult")
    assert all("Box2D construction forbidden" in row.findtext(".//{*}Message", default="")
               for row in rows if row.attrib["outcome"] == "Failed")
    return dict(Counter(r.attrib["outcome"] for r in rows))


def compare_cost(a, b):
    for previous, repeated in zip(a["Workloads"], b["Workloads"], strict=True):
        assert (previous["Id"], previous["Accepted"], previous["Repetitions"]) == (
            repeated["Id"], repeated["Accepted"], repeated["Repetitions"])
        assert repeated["AllAccepted"]
        assert [x["Steps"] for x in previous["C"]] == [x["Steps"] for x in repeated["C"]]
        for parent, result in zip(previous["R"], repeated["R"], strict=True):
            assert (parent["Name"], parent["Mesh"]) == (result["Name"], result["Mesh"])
            assert [r["Digest"] for r in parent["Repetitions"]] == [r["Digest"] for r in result["Repetitions"]]


def costs(root):
    summary = {}
    for population in ("R2-boot", "pitch-heave"):
        cases = load(root / "cost" / f"{population}.json.gz")["Workloads"]
        compared = []
        for case in cases:
            assert case["AllAccepted"]
            runs = case["R"]
            for fast in [run for run in runs if run["Name"].endswith("-shared-geometry")]:
                default = next(run for run in runs if run["Name"] == population and run["Mesh"] == fast["Mesh"])
                assert [r["Digest"] for r in fast["Repetitions"]] == [r["Digest"] for r in default["Repetitions"]]
                assert [r["End"] for r in fast["Repetitions"]] == [r["End"] for r in default["Repetitions"]]
            c = case["C"]
            row = {"Case": case["Id"], "Horizon": case["Accepted"], "Repetitions": case["Repetitions"],
                   "C": {k: sum(q[k] for q in c) for k in ("TotalCpu", "Wall", "Allocated", "ControllerCpu")}}
            for v in [run for run in runs if run["Mesh"] == .010]:
                reps = v["Repetitions"]
                row[v["Name"]] = {k: sum(q["Cost"][k] for q in reps) for k in
                                  ("TotalCpu", "Wall", "PlantWall", "GeometryWall", "Allocated", "ControllerCpu")}
            compared.append(row)
        summary[population] = compared
    return summary


def verify(root, previous):
    frozen = load(root / "references/reference-parity.json")
    assert len(frozen["Exact"]) == 7 and len(frozen["Reduced"]) == 24
    for case in frozen["Exact"]:
        same_c(case["Expected"], case["Actual"])
    assert all(x["Expected"] is None or x["Expected"] == x["Digest"] for x in frozen["Reduced"])
    old_reaction = load(previous / "independent/reaction-front.json.gz")
    repeated_reaction = load(root / "references/reaction-front.json.gz")
    assert old_reaction == repeated_reaction
    reviews = sum(len(x["Reviews"]) for x in repeated_reaction["Cases"])
    assert reviews == 471
    compare_cost(load(previous / "independent/cost.json.gz"), load(root / "references/same-host.json.gz"))
    mechanical = load(root / "mechanics/qualification.json")
    assert len(mechanical["Results"]) == 288
    for path in (root / "mechanics").glob("*.json.gz"):
        evidence = load(path)
        for row in evidence["Results"]:
            assert row["GeometryReplayEqual"]
            if row["Row"]["Accepted"] > 0:
                assert row["MinimumBoundary"] >= .50 and row["MinimumGround"] > 0
    slides = {}
    for variant in ("R2-boot", "pitch-heave"):
        folder = root / "sliding" / variant
        trials = load(folder / "sliding-summary.json")["Rows"]
        assert len(trials) >= 240
        for path in folder.glob("*.json.gz"):
            case = load(path)
            for candidate in case["Archived"]:
                for mesh in candidate["Meshes"]:
                    assert mesh["CommandOnly"]
                    row = mesh["Row"]
                    assert row["Accepted"] == 0 or row["Sweep"] >= .50 and row["Ground"] > 0
        slides[variant] = {"Trials": len(trials), "LongestAccepted": max(x["Accepted"] for x in trials),
                           "LongestSampledSlip": max(x["SlideSeconds"] for x in trials),
                           "AcceptedHorizons": dict(Counter(v for x in trials for v in x["AcceptedHorizons"])),
                           "SlideHorizons": dict(Counter(v for x in trials for v in x["QualifiedSlideHorizons"]))}
    recourse = load(root / "recourse/recourse-summary.json")
    assert recourse["Unique"] >= 60
    for name in recourse["Archived"]:
        row = load(root / "recourse" / (name + ".json.gz"))
        same_c(row["Tape"]["Expected"], row["Replay"])
    discovery = load(root / "ci/discovery.json")
    assert discovery["FullDiscovered"] == discovery["UnionShards"] == 3271
    assert not (discovery["Extra"] or discovery["Missing"] or discovery["UnintendedDuplicates"])
    comparison = load(root / "ci/comparison.json")
    assert comparison["LocalParentCount"] == comparison["LocalStudyCount"] == 448
    assert not comparison["StudyOnly"] and not comparison["ParentOnly"]
    model = regression(root / "regression/model.trx.gz")
    control = regression(root / "regression/native-control.trx.gz")
    assert model == {"Passed": 78, "Failed": 10} and control == {"Passed": 24}
    return {"References": {"C": 7, "R": 24, "ReactionReviews": reviews}, "GeometryAndMechanics": len(mechanical["Results"]),
            "Gates": mechanical["Gates"], "Slides": slides, "Cost": costs(root),
            "D54": {"Trials": len(recourse["Rows"]), "DistinctInitial": recourse["Unique"],
                    "Complete": sum(x["Bend"]["Completed"] for x in recourse["Rows"]),
                    "Furthest": max(recourse["Rows"], key=lambda x: x["Station"]),
                    "LongestCorridor": max(recourse["Rows"], key=lambda x: x["Corridor"])},
            "Regression": {"MODEL": model, "NativeControlAndInvariants": control, "ReducedNativeQualified": False},
            "Discovery": {k: v for k, v in discovery.items() if k not in ("Full", "Shards")}}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    result = verify(args.root, args.root.parent / "speedway237")
    summary = args.root / "analysis.json"
    if args.seal:
        store(summary, result)
        store(args.root / "manifest.json", seal(args.root))
    else:
        assert load(summary) == json.loads(json.dumps(result))
        assert load(args.root / "manifest.json") == seal(args.root)
    print(f'{result["GeometryAndMechanics"]} mechanically replayed cases, {result["D54"]["Trials"]} D-54 forks, '
          f'{result["Discovery"]["FullDiscovered"]} uniquely assigned CI cases')
