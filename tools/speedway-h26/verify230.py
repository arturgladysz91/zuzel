"""Check the matched outside-line archives and seal Study #230 evidence."""

import argparse
import json
import math
from pathlib import Path

from verify229 import load, manifest, verify_tape


def merit(row):
    value = row["Metrics"]
    return (not value["Completed"], value["Seconds"] if value["Completed"] else -value["End"])


def verify(root):
    original_rows = load(root / "screen/screen.json")
    assert len(original_rows) == 76
    origin = original_rows[0]["Root"]
    assert {r["Plan"]["Fraction"] for r in original_rows[1:]} == {.75, .85, .90, .95, None}
    assert len({r["Plan"]["Technique"] for r in original_rows[1:]}) == 5
    verified = {p.name.removesuffix(".verified.json"): load(p) for p in (root / "replay").glob("*.verified.json")}
    counts = {}
    width_trials = []
    sizes = {"screen": 75, "refine": 75, "anchor": 76, "focus": 56, "isolate": 29, "repeat": 1}
    for folder, size in sizes.items():
        rows = load(root / folder / "screen.json")
        assert all(r["Root"] == origin for r in rows)
        assert len({r["Id"] for r in rows}) == len(rows)
        proposals = [r for r in rows if r["Plan"] is not None]
        assert len(proposals) == size
        counts[folder] = {"attempts": len(proposals), "complete": sum(r["Metrics"]["Completed"] for r in proposals),
                          "repeat": sum(bool(r["Following"] and r["Following"]["Completed"]) for r in proposals)}
        for r in rows:
            data = load(root / folder / (r["Id"] + ".json.gz"))
            assert data["Result"] == r and data["Tape"]["Seed"] == origin
            verify_tape(data["Tape"])
            assert all(a["Time"] < b["Time"] for a, b in zip(data["Profile"], data["Profile"][1:]))
            assert all("CentreOuterMeters" in p and "RearSlipAngle" in p and "Curvature" in p for p in data["Profile"])
            if folder != "repeat":
                width_trials.append(width_trial(folder, r, data))
            for measured in (r["Metrics"], r["Following"]):
                if measured and measured["Completed"]:
                    assert measured["Boundary"] >= .5 and measured["Ground"] > 0
            if r["Id"] in verified:
                receipt = verified[r["Id"]]
                assert receipt["CommandOnly"] and receipt["Exact"]
                assert receipt["Replayed"]["States"] == data["Tape"]["Expected"]["States"]
        if proposals:
            counts[folder]["best"] = min(proposals, key=merit)["Id"]
    assert {"recovery-21", "isolated-turn-03", "repeat-isolated-turn-03", "focused-925-0"} <= set(verified)
    counts["independent replays"] = len(verified)
    return counts, width_trials


def width_trial(folder, row, archive):
    end = archive["First"]
    straight = [p for p in archive["Profile"] if end["Exit"] <= p["Station"] < end["Entry"]]
    longest_stable_fraction = None
    stable = []
    released = None
    high_drive = False
    for i, point in enumerate(straight):
        heading = math.remainder(point["VelocityHeading"] - point["RoadHeading"], 2 * math.pi)
        if abs(heading) <= .04 and abs(point["RollRate"]) <= .50:
            stable.append(point)
            while len(stable) > 1 and point["Time"] - stable[1]["Time"] >= .25:
                stable.pop(0)
            if point["Time"] - stable[0]["Time"] >= .25:
                reached = min(r["FractionOfWidth"] for r in stable)
                longest_stable_fraction = max(longest_stable_fraction or 0, reached)
        else:
            stable = []
        high_drive |= point["Drive"] >= .50
        if high_drive and released is None and point["Drive"] <= .10:
            at_end = next((j for j in range(i, len(straight)) if straight[j]["Time"] - point["Time"] >= .20), None)
            if at_end is not None and all(p["Drive"] <= .10 for p in straight[i:at_end + 1]):
                released = {k: point[k] for k in ("Station", "Time", "Kph", "FractionOfWidth", "CentreOuterMeters")}
    return {"Stage": folder, "Id": row["Id"], "Completed": row["Metrics"]["Completed"],
            "WidthTarget": row["Plan"]["Fraction"] if row["Plan"] else None,
            "HeldOuterFraction": longest_stable_fraction, "PrincipalRelease": released}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    counts, width_trials = verify(args.root)
    print(json.dumps(counts, indent=2))
    receipt = args.root / "manifest.json"
    widths = args.root / "width-audit.json"
    if args.seal:
        widths.write_text(json.dumps(width_trials, indent=2) + "\n", encoding="utf-8", newline="\n")
        receipt.write_text(json.dumps(manifest(args.root), indent=2) + "\n", encoding="utf-8", newline="\n")
    else:
        assert load(widths) == width_trials
        assert load(receipt) == manifest(args.root)
