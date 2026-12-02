"""Verify H47-H evidence and seal all published command and state histories."""
import argparse
import gzip
import hashlib
import json
from pathlib import Path

from verify219 import regression


def load(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8-sig") as stream:
            return json.load(stream)
    return json.loads(path.read_text(encoding="utf-8-sig"))


def verify(root):
    reference = load(root / "references.json")
    assert len(reference["Runs"]) == 11 and all(x["Exact"] for x in reference["Runs"])
    assert reference["Recovery30"] < reference["Recovery40"]
    runtime = load(root / "runtime.json")
    assert runtime["WorkerCount"] == 1 and runtime["Exact"] and runtime["Complete"]
    assert runtime["PhysicalReactionSeconds"] == .05
    forces = load(root / "force-envelope.json")["Cases"]
    assert len(forces) == 204 and all(x["ActiveSeconds"] >= .15 for x in forces)
    assert {x["Drive"] for x in forces} == {0, .33, .67, 1}
    comparison = load(root / "comparison.json")
    result = {}
    for mode, budget in (("turn-in", 60), ("whole", 66), ("linked", 60), ("recovery", 50)):
        rows = load(root / f"{mode}.json")["Results"]
        assert len(rows) == budget and len({r["Plan"]["Id"] for r in rows}) == budget
        for r in rows:
            name = r["Plan"]["Id"]
            history = load(root / f"{mode}-tapes/{name}.json.gz")
            tape = history["Tape"]
            assert history["Trial"] == r and tape["Expected"] == r["Digest"]
            assert len(tape["Schedule"]) == r["Digest"]["Steps"]
            if r["Metrics"]["Completed"]:
                assert r["Metrics"]["Boundary"] >= .5 and r["Metrics"]["Ground"] > 0
                assert r["Metrics"]["End"] >= r["Window"]["Finish"]
        for witness in load(root / f"{mode}-promoted.json"):
            archive = load(root / (witness["Id"] + "-replay.json.gz"))
            assert archive["Exact"] and len(archive["AcceptedStates"]) == archive["Trial"]["Digest"]["Steps"]
            if archive["AcceptedStates"]:
                assert archive["AcceptedStates"][-1]["After"] == archive["Trial"]["Digest"]["End"]["State"]
        result[mode] = {"attempts": len(rows), "complete": sum(r["Metrics"]["Completed"] for r in rows)}
        if mode == "recovery":
            fastest = min((r for r in rows if r["Metrics"]["Completed"]), key=lambda r: r["Metrics"]["Seconds"])
            assert fastest == comparison["recovery"]["BestComplete"]
            archive = load(root / (fastest["Plan"]["Id"] + "-exact-process.json.gz"))
            assert archive["Exact"] and archive["Trial"] == fastest and archive["Tape"]["Expected"] == fastest["Digest"]
            assert fastest["Metrics"]["PeakKph"] > 100
    slide = load(root / "turn-120-08-exact-process.json.gz")
    assert slide["Exact"] and slide["Trial"]["Metrics"]["PeakKph"] > 100
    held = load(root / "held.json")
    assert held["Freeze"] == load(root / "freeze.json") and len(held["Cases"]) == 4
    assert {r["Name"] for r in held["Cases"]} == {r["Name"] for r in held["Freeze"]["Starts"]}
    assert all(r["Exact"] and r["Name"].startswith("held-") for r in held["Cases"])
    for case in held["Cases"]:
        run = load(root / (case["Name"] + ".json.gz"))
        assert run["ArchivedCommands"] == 0 and run["Case"] == case
        assert run["Tape"]["Expected"] == case["Digest"]
    nominal = load(root / "nominal-transfer.json")
    assert len(nominal) == 3
    for row in nominal:
        case = row["Result"]
        run = load(root / (case["Name"] + ".json.gz"))
        assert run["ArchivedCommands"] == 0 and run["Case"] == case and case["Exact"]
    periodic = load(root / "periodic.json")
    assert periodic["NativeWorlds"] == 0 and periodic["SelectedLocal"] == fastest["Plan"]["Id"]
    assert len(periodic["Cases"]) == 2
    for case in periodic["Cases"]:
        run = load(root / (case["Name"] + ".json.gz"))
        assert run["ArchivedCommands"] == case["ArchivedCommands"] == 0
        assert run["Exact"] and case["Exact"] and run["Tape"]["Expected"] == case["Digest"]
    parent, parent_failed = regression(root / "parent.trx.gz")
    now, now_failed = regression(root / "current.trx.gz")
    assert now == parent and now_failed == parent_failed
    assert all("Box2D construction forbidden" in text for text in now_failed.values())
    return {"References": len(reference["Runs"]), "ForcePulses": len(forces), "Trials": result,
            "FastestCompleteRecovery": fastest["Plan"]["Id"],
            "HeldFour": sum(r["Four"] for r in held["Cases"]),
            "PeriodicFour": sum(r["Complete"] for r in periodic["Cases"]), "Regression": now}


def manifest(root):
    result = {}
    for path in sorted(root.rglob("*")):
        if not path.is_file() or path.name == "manifest.json":
            continue
        with path.open("rb") as stream:
            result[path.relative_to(root).as_posix()] = {"bytes": path.stat().st_size,
                                                      "sha256": hashlib.file_digest(stream, "sha256").hexdigest()}
    return result


if __name__ == "__main__":
    options = argparse.ArgumentParser(description=__doc__)
    options.add_argument("root", type=Path)
    options.add_argument("--seal", action="store_true")
    args = options.parse_args()
    validated = verify(args.root)
    receipt = args.root / "manifest.json"
    if args.seal:
        receipt.write_text(json.dumps(manifest(args.root), indent=2) + "\n", encoding="utf-8", newline="\n")
    else:
        assert manifest(args.root) == load(receipt)
    print(json.dumps(validated, indent=2))
