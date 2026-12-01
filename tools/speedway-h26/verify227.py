"""Check Study #227 receipts and their committed evidence manifest."""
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


def validate(root):
    a225 = load(root / "A225-trajectory.json.gz")
    assert len(a225["Rows"]) == a225["Expected"]["Steps"] == 46610
    distances = load(root / "usable-acceleration.json")["Straights"]
    assert len(distances) == 8 and all(abs(x["ReferenceMeters"] - 62) < 1e-6 for x in distances)
    assert abs(distances[2]["PeakKph"] - 90.6264) < .001
    probes = load(root / "A225-full-drive-opportunities.json")["Cases"]
    assert len(probes) == 136 and all(x["Delay"] == .05 for x in probes)
    assert all(x["Ground"] > 0 and x["Boundary"] >= .5 for x in probes if x["Reached"])

    outcomes = {}
    for mode, count in (("screen", 66), ("refine", 55), ("pace", 50), ("reserve", 50), ("opening", 50)):
        summary = load(root / f"{mode}-trials.json")
        rows = summary["Results"]
        assert len(rows) == count and len({x["Proposal"]["Id"] for x in rows}) == count
        assert all(t["Ground"] > 0 and t["Boundary"] >= .50 and t["End"] >= summary["End"]
                   for t in rows if t["Complete"])
        outcomes[mode] = sum(t["Complete"] for t in rows)

    reserve = load(root / "reserve-trials.json")["Results"]
    qualified = [x for x in reserve if x["Complete"]]
    selected = set() if not qualified else {
        min(qualified, key=lambda x: x["ApexSeconds"])["Proposal"]["Id"],
        max(qualified, key=lambda x: x["PeakKph"])["Proposal"]["Id"]}
    for key in {"A-frozen", "C-07", "D-10", "E-13", "A-drive-2", *selected}:
        trace = load(root / f"witness-{key}.json.gz")
        assert trace["ReplayEqual"] and len(trace["Schedule"]) == trace["Digest"]["Steps"]
    for group in ("factorial", "factorial-apex"):
        rows = load(root / f"{group}.json")["Cases"]
        prefix = "apex-" if group.endswith("apex") else ""
        matched = rows[:4]
        assert all(x["ReplayEqual"] for x in matched)
        seeds = {json.dumps(load(root / f"{prefix}{x['Trial']['Proposal']['Id']}.json.gz")["Witness"]["Seed"], sort_keys=True)
                 for x in matched}
        assert len(seeds) == 1
    exits = load(root / "confirmed-exit-potential.json")["Cases"]
    assert [r["Requested"] for r in exits] == [75, 80, 85, 90]
    assert all((r["Source"] is None and r["Diagnostic"] is None) or r["SameReachedState"] for r in exits)
    for name in ("apex-onset-40", "exit-90-straight-diagnostic"):
        independent = load(root / f"{name}-independent-process.json")
        assert independent["Equal"] and independent["Expected"] == independent["Result"]
    autonomous = load(root / "autonomy.json")
    assert autonomous["NativeWorlds"] == 0 and autonomous["Cases"]
    assert all(x["ArchivedCommands"] == 0 and x["Exact"] for x in autonomous["Cases"])
    for x in autonomous["Cases"]:
        if x["Complete"]:
            receipt = load(root / f"{x['proposal']['Id']}-independent-process.json")
            assert receipt["Equal"] and receipt["Result"] == x["Live"]
    before, before_fail = regression(root / "parent.trx.gz")
    after, after_fail = regression(root / "current.trx.gz")
    assert before == after and before_fail == after_fail
    assert all("Box2D construction forbidden" in error for error in after_fail.values())
    return {"Straights": len(distances), "SafeLocalProbes": sum(x["Reached"] for x in probes), "LinkedStages": outcomes,
            "AutonomousFour": sum(x["Complete"] for x in autonomous["Cases"]), "Regression": after}


def manifest(root):
    result = {}
    for path in sorted(root.iterdir()):
        if path.name == "manifest.json" or not path.is_file():
            continue
        with path.open("rb") as stream:
            result[path.name] = {"bytes": path.stat().st_size, "sha256": hashlib.file_digest(stream, "sha256").hexdigest()}
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    options = parser.parse_args()
    results = validate(options.root)
    published = options.root / "manifest.json"
    if options.seal:
        published.write_text(json.dumps(manifest(options.root), indent=2) + "\n", encoding="utf-8", newline="\n")
    else:
        assert manifest(options.root) == load(published)
    print(json.dumps(results, indent=2))
