"""Compare the independently rerun #237 mechanisms with the published receipts."""
import argparse
from collections import Counter
import gzip
import json
from pathlib import Path
import xml.etree.ElementTree as ET

from results237 import load, same_c


def regression(path):
    tree = ET.parse(path)
    rows = tree.findall(".//{*}UnitTestResult")
    counts = dict(Counter(row.attrib["outcome"] for row in rows))
    failures = {row.attrib["testName"]: row.findtext(".//{*}Message") for row in rows
                if row.attrib["outcome"] == "Failed"}
    return counts, failures


def compare_reload(published, fresh):
    frozen = load(published / "mechanics/mechanical-results.json")
    rerun = load(fresh / "mechanics/mechanical-results.json")
    frozen_cases = {case["Id"] for case in frozen["Cases"]}
    assert frozen_cases == {case["Id"] for case in rerun["Cases"]}
    exact_c, reduced = 0, 0
    for name in sorted(frozen_cases):
        a = load(published / "mechanics" / (name + ".json.gz"))
        b = load(fresh / "mechanics" / (name + ".json.gz"))
        same_c(a["C"]["Replayed"], b["C"]["Replayed"])
        same_c(b["Tape"]["Expected"], b["C"]["Replayed"])
        assert b["C"]["CommandOnly"] and b["C"]["Exact"]
        exact_c += 1
        for parent, result in zip(a["Variants"], b["Variants"], strict=True):
            assert parent["Name"] == result["Name"]
            for x, y in zip(parent["Receipts"], result["Receipts"], strict=True):
                assert x["Row"]["Mesh"] == y["Row"]["Mesh"]
                assert x["Row"]["Digest"] == y["Row"]["Digest"] == y["Replayed"]
                reduced += 1
    a = load(published / "rotation/isolated-coupling.json")["Cases"]
    b = load(fresh / "rotation/isolated-coupling.json")["Cases"]
    rotations = 0
    for parent, result in zip(a, b, strict=True):
        assert parent["Id"] == result["Id"]
        for x, y in zip(parent["Rows"], result["Rows"], strict=True):
            assert x["Variant"] == y["Variant"] and x["Digest"] == y["Digest"] == y["Replayed"]
            rotations += 1
    a = load(published / "rotation/coupled-boot-mesh.json")
    b = load(fresh / "rotation/coupled-boot-mesh.json")
    meshes = 0
    for parent, result in zip(a, b, strict=True):
        assert parent["Id"] == result["Id"]
        for x, y in zip(parent["Rows"], result["Rows"], strict=True):
            assert x["Mesh"] == y["Mesh"] and x["Digest"] == y["Digest"] == y["Replayed"]
            meshes += 1
    return {"ExactC": exact_c, "ReducedVariants": reduced, "RotationalAblations": rotations, "BootMeshes": meshes}


def measure_cost(published, fresh):
    a = load(published / "cost/same-host.json.gz")
    b = load(fresh / "cost/same-host.json.gz")
    workloads = []
    for expected, actual in zip(a["Workloads"], b["Workloads"], strict=True):
        assert (expected["Id"], expected["Accepted"], expected["Repetitions"]) == (
            actual["Id"], actual["Accepted"], actual["Repetitions"])
        assert actual["AllAccepted"]
        assert all(x["Steps"] == y["Steps"] and y["ControllerCpu"] == 0
                   for x, y in zip(expected["C"], actual["C"], strict=True))
        for parent, result in zip(expected["R"], actual["R"], strict=True):
            assert (parent["Name"], parent["Mesh"]) == (result["Name"], result["Mesh"])
            assert [r["Digest"] for r in parent["Repetitions"]] == [r["Digest"] for r in result["Repetitions"]]
        measurements = {"C": {k: sum(q[k] for q in actual["C"]) for k in ("TotalCpu", "Allocated", "Wall")}}
        for name in ("R0", "R2", "R2-boot"):
            run = next(r for r in actual["R"] if r["Name"] == name and r["Mesh"] == .01)
            measurements[name] = {k: sum(q["Cost"][k] for q in run["Repetitions"])
                                  for k in ("TotalCpu", "Allocated", "PlantWall", "GeometryWall")}
        workloads.append({"Case": actual["Id"], "AcceptedSeconds": actual["Accepted"],
                          "Repetitions": actual["Repetitions"], "Measurements": measurements})
    return {"Host": b["Host"], "Runtime": b["Runtime"], "Workloads": workloads}


def check_reaction(fresh):
    receipt = load(fresh / "reaction-front/reaction-front.json.gz")
    assert receipt["ReactionSeconds"] == .05 and receipt["NoNewRequests"]
    report = []
    for case in receipt["Cases"]:
        reviews = case["Reviews"]
        assert reviews and all(r["MatchingArchivedSteps"] > 0 for r in reviews if r["ReachedActivation"])
        assert all(abs(r["EarliestActivation"] - r["Start"]["State"]["Time"] - .05) < 1e-8 for r in reviews)
        refusals = [r for r in reviews if not r["ReachedActivation"]]
        assert all(r["Rejected"]["Reason"] == "swept boundary clearance" and
                   r["Rejected"]["Candidate"]["Time"] < r["EarliestActivation"] for r in refusals)
        blocked = refusals[0] if refusals else None
        assert blocked == case["FirstBlocked"]
        report.append({"Case": case["Name"], "Reviews": len(reviews),
                       "Blocked": len(refusals),
                       "MatchedArchivedSteps": sum(r["MatchingArchivedSteps"] for r in reviews),
                       "FirstBlockedStation": blocked["Start"]["Distance"] if blocked else None})
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("published", type=Path)
    parser.add_argument("fresh", type=Path)
    parser.add_argument("regression", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    base, guards = regression(args.published / "regression/model.trx")
    model, repeated_guards = regression(args.regression / "model.trx")
    native, native_failures = regression(args.regression / "native-control.trx")
    assert base == model == {"Passed": 74, "Failed": 10} and guards == repeated_guards
    assert native == {"Passed": 20} and not native_failures
    assert all("Box2D construction forbidden" in text for text in guards.values())
    result = {"MechanicalParity": compare_reload(args.published, args.fresh),
              "EqualWorkload": measure_cost(args.published, args.fresh),
              "ReactionFront": check_reaction(args.fresh),
              "Regression": {"Model": model, "NativeControl": native, "NativeReducedQualification": False}}
    raw = json.dumps(result, indent=2, allow_nan=False).encode() + b"\n"
    args.output.mkdir(parents=True, exist_ok=True)
    (args.output / "summary.json").write_bytes(raw)
    for name in ("model.trx", "native-control.trx"):
        (args.output / (name + ".gz")).write_bytes(gzip.compress((args.regression / name).read_bytes(), mtime=0))
    print(raw.decode())


if __name__ == "__main__":
    main()
