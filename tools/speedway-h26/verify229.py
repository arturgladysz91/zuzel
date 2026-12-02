"""Check H48-S coverage, continuous command archives and the evidence manifest."""

import argparse
import gzip
import hashlib
import json
from pathlib import Path


def load(path):
    open_file = gzip.open if path.suffix == ".gz" else open
    with open_file(path, "rt", encoding="utf-8-sig") as stream:
        return json.load(stream)


def verify_tape(tape):
    queue = tape["Tape"]
    assert len(queue) >= tape["Seed"]["State"]["Next"]
    assert len(tape["Schedule"]) == tape["Expected"]["Steps"]
    assert all(a["Requested"] <= b["Requested"] and a["Time"] <= b["Time"] for a, b in zip(queue, queue[1:]))
    assert all(abs(q["Time"] - q["Requested"] - .05) < 1e-8 for q in queue if q["Requested"] >= tape["Seed"]["State"]["Time"])


def verify(root):
    reference_names = {"autonomous-refine-10", "fast-straight", "linked-41", "turn-120-08",
                       "recovery-01", "recovery-21", "recovery-47", "recovery-49",
                       "held-A", "held-B", "held-C", "held-D", "periodic-original-switch", "periodic-earlier-preparation"}
    assert {p.name.removesuffix(".json.gz") for p in (root / "references").glob("*.json.gz")} == reference_names
    for name in reference_names:
        row = load(root / "references" / (name + ".json.gz"))
        assert row["Exact"] and all(row["Expected"][k] == row["Actual"][k] for k in ("States", "Dynamics", "Schedule", "End"))
    screen = load(root / "screen/screen.json")
    assert len(screen) == 60 and len({row["Id"] for row in screen}) == 60
    for row in screen:
        tape = load(root / "screen" / (row["Id"] + ".tape.json.gz"))
        verify_tape(tape)
        assert load(root / "screen" / (row["Id"] + ".measurements.json.gz"))["Result"] == row
    summary = {}
    for folder, index, count, metrics in (("preparation", "linked", 60, "First"), ("refine", "refinements", 60, "Metrics"),
                                          ("extension", "linked", 64, "Second"), ("followup", "linked", 60, "Second"),
                                          ("limit", "linked", 50, "Second")):
        trials = load(root / folder / (index + ".json"))
        names = {row["Plan"]["Id"] if "Plan" in row else row["Id"] for row in trials}
        assert len(trials) == len(names) == count
        summary[folder] = sum(row[metrics]["Completed"] for row in trials)
        for name in names:
            proof = load(root / folder / (name + ".json.gz"))
            verify_tape(proof["Tape"])
            result = proof["Result"][metrics]
            if result["Completed"]:
                assert result["Ground"] > 0 and result["Boundary"] >= .5 and result["Seconds"] > 0
    fresh = load(root / "autonomy/held.json")
    freeze = load(root / "autonomy/freeze.json")
    assert len(fresh) == len(freeze["Starts"]) == 4
    for row in fresh:
        tape = load(root / "autonomy" / (row["Name"] + ".tape.json.gz"))
        verify_tape(tape)
        assert tape["Seed"]["State"]["Next"] == 0
        assert load(root / "autonomy" / (row["Name"] + ".run.json.gz"))["ArchivedCommands"] == 0
    summary["fresh four-lap completions"] = sum(row["Complete"] for row in fresh)
    independently_replayed = [load(p) for p in (root / "replay").glob("*.verified.json")]
    assert len(independently_replayed) >= 10 and all(row["Exact"] and row["CommandOnly"] for row in independently_replayed)
    summary["independent replays"] = len(independently_replayed)
    limit = load(root / "limit/linked.json")
    double_fast = [r for r in limit if r["First"]["Completed"] and r["Second"]["Completed"] and
                   r["First"]["PeakKph"] > 100 and r["Second"]["PeakKph"] > 100]
    assert len(double_fast) == 6 and all(r["Root"] == double_fast[0]["Root"] for r in double_fast)
    fastest = min(double_fast, key=lambda row: row["Second"]["Seconds"])
    highest = max(double_fast, key=lambda row: row["Second"]["PeakKph"])
    for row in (fastest, highest):
        ident = row["Plan"]["Id"]
        tape = load(root / "limit" / (ident + ".json.gz"))["Tape"]
        receipt = load(root / "replay" / (ident + ".verified.json"))
        states = load(root / "replay" / (ident + ".states.json.gz"))
        assert receipt["Replayed"]["States"] == tape["Expected"]["States"]
        assert len(states["Accepted"]) == tape["Expected"]["Steps"]
        assert states["Accepted"][-1]["After"] == tape["Expected"]["End"]["State"]
    runtime = load(root / "runtime/runtime.json")
    assert runtime["Complete"] and runtime["Exact"] and runtime["PhysicalReactionSeconds"] == .05
    summary["two-straight fastest seconds"] = fastest["Second"]["Seconds"]
    summary["highest complete second straight"] = highest["Second"]["PeakKph"]
    return summary


def manifest(root):
    sealed = {}
    for file in sorted(root.rglob("*")):
        if file.is_file() and file.name != "manifest.json":
            with file.open("rb") as stream:
                sealed[file.relative_to(root).as_posix()] = {"bytes": file.stat().st_size,
                                                            "sha256": hashlib.file_digest(stream, "sha256").hexdigest()}
    return sealed


def entry_validation(root):
    result = []
    for row in load(root / "screen/screen.json"):
        ident = row["Id"]
        tape = load(root / "screen" / (ident + ".tape.json.gz"))
        measurements = load(root / "screen" / (ident + ".measurements.json.gz"))
        activation = tape["Seed"]["State"]["Time"] + .05
        early = [p for p in measurements["Profile"] if activation < p["Time"] <= activation + .20]
        projected = row["Authority"]["InstantaneousEstimatedInwardCurvature"]
        measured = max((p["Curvature"] for p in early), default=None)
        result.append({"Id": ident, "InitialProjectedInwardCurvaturePerM": projected,
                       "MeasuredMaxInwardCurvaturePerM": measured, "SampleCount": len(early),
                       "ExceedsFrozenProjection": measured is not None and measured > projected,
                       "Stop": row["Stop"], "FinishWindow": row["FinishedWindow"]})
    return {"WindowSecondsAfterActivation": .20, "Method": "Compare frozen-state projection with sampled accepted-path curvature.",
            "ExceedsFrozenProjection": sum(r["ExceedsFrozenProjection"] for r in result), "Cases": result}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    print(json.dumps(verify(args.root), indent=2))
    receipt = args.root / "manifest.json"
    validation = args.root / "screen/entry-validation.json"
    if args.seal:
        validation.write_text(json.dumps(entry_validation(args.root), indent=2) + "\n", encoding="utf-8", newline="\n")
        receipt.write_text(json.dumps(manifest(args.root), indent=2) + "\n", encoding="utf-8", newline="\n")
    else:
        assert load(validation) == entry_validation(args.root)
        assert load(receipt) == manifest(args.root)
