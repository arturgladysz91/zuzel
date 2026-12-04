"""Check the H53-L experiment evidence and seal the exact files."""
import argparse
import collections
import gzip
import re
import statistics
from pathlib import Path

from results233 import load, manifest, same, write
from verify219 import regression


def verify(root):
    base = load(root / "baseline/baselines.json")
    assert len(base["rows"]) == 26 and base["PriorHoldouts"] == 20
    assert all(r["Exact"] and same(r["Expected"], r["Actual"]) for r in base["rows"])
    library = load(root / "train/library.json.gz")
    library_summary = load(root / "train/library-summary.json")
    assert len(library["Examples"]) == library["Verified"] == library_summary["Verified"]
    assert library_summary["CompactForecastParity"] > 0
    assert len(set(e["Technique"] for e in library["Examples"])) == 9
    assert all(e["Boundary"] >= .50 and e["Ground"] > 0 and e["Seconds"] == .110 for e in library["Examples"])
    original = gzip.decompress((root / "train/library-original.json.gz").read_bytes())
    reviewed = gzip.decompress((root / "train/library.json.gz").read_bytes())
    label = rb'("Technique":\s*)[0-8]'
    assert re.sub(label, rb"\1?", original) == re.sub(label, rb"\1?", reviewed)
    bench = load(root / "benchmark/benchmark.json")
    assert bench["ReferenceExact"] and bench["Workers"] == 1 and bench["ReactionSeconds216"] == .05
    hold = load(root / "held/held.json")
    assert len(hold["Freeze"]["Fresh"]) == 20 and len(hold["Runs"]) == 29
    assert hold["Freeze"]["Policy"] == bench["Candidate"]
    for directory, rows in (("benchmark", bench["Runs"]), ("held", hold["Runs"])):
        for row in rows:
            proof = load(root / directory / (row["Name"] + ".json.gz"))
            assert row["Exact"] and proof["CommandOnly"] and same(proof["Tape"]["Expected"], row["Digest"])
            assert all(q["Time"] - q["Requested"] >= .05 - 1e-10 for q in proof["Tape"]["Tape"])
            if row["Full"]:
                assert row["Digest"]["Boundary"] >= .50 and row["Digest"]["Ground"] > 0
    sport = load(root / "sport/sport.json")
    for group in ("Discovery", "Refined"):
        trials = sport[group]
        assert len(trials) == 60 and all(r["Exact"] for r in trials)
        assert sport[group + "Unique"] == len({r["Commands"] for r in trials})
        assert all(r["First"]["Boundary"] >= .5 and r["First"]["Ground"] > 0
                   for r in trials if r["First"]["Completed"])
    hybrid = root / "hybrid"
    hb = load(hybrid / "benchmark/benchmark.json")
    hh = load(hybrid / "held/held.json")
    hs = load(hybrid / "sport/sport.json")
    hm = load(hybrid / "multi/multi.json")
    assert hb["ReferenceExact"] and hb["Candidate"] == "H" and hh["Freeze"]["Policy"] == "H"
    assert same(hb["Runs"][1]["Digest"], hb["Runs"][2]["Digest"])
    assert len(hh["Runs"]) == 29 and len(hh["Freeze"]["Fresh"]) == 20
    initial = {(s["SpeedDelta"], s["LaneDelta"], s["RiderMassDelta"]) for s in hold["Freeze"]["Fresh"]}
    followup = {(s["SpeedDelta"], s["LaneDelta"], s["RiderMassDelta"]) for s in hh["Freeze"]["Fresh"]}
    assert initial.isdisjoint(followup)
    assert hm["SameMotion"] and hm["LiveControllers"] and not hm["SharedWorld"]
    for directory, rows in (("benchmark", hb["Runs"]), ("held", hh["Runs"])):
        for row in rows:
            proof = load(hybrid / directory / (row["Name"] + ".json.gz"))
            assert row["Exact"] and proof["CommandOnly"] and same(proof["Tape"]["Expected"], row["Digest"])
            assert all(q["Time"] - q["Requested"] >= .05 - 1e-10 for q in proof["Tape"]["Tape"])
            if row["Full"]:
                assert row["Digest"]["Boundary"] >= .50 and row["Digest"]["Ground"] > 0
    for group in ("Discovery", "Refined"):
        trials = hs[group]
        assert len(trials) == 60 and all(r["Exact"] for r in trials)
        assert hs[group + "Unique"] == len({r["Commands"] for r in trials})
        assert all(r["First"]["Boundary"] >= .5 and r["First"]["Ground"] > 0
                   for r in trials if r["First"]["Completed"])
    anchor = load(hybrid / "anchored/anchored.json")
    assert len(anchor["Trials"]) == 60 and all(r["Exact"] for r in anchor["Trials"])
    assert anchor["Unique"] == len({r["Commands"] for r in anchor["Trials"]})
    assert anchor["Control"]["Completed"]
    online = load(hybrid / "online/online.json")
    assert online["Attempted"] and online["Result"]["Exact"]
    assert online["Source"]["Name"] == min(
        (r for r in anchor["Trials"] if r["First"]["Completed"]), key=lambda r: r["First"]["Seconds"]
    )["Name"]
    cause = load(root / "causes/causes.json")
    assert [r["TargetKph"] for r in cause["Cases"]] == [105, 110, 115, 120]
    multi = load(root / "multi/multi.json")
    assert multi["SameMotion"] and multi["LiveControllers"] and not multi["SharedWorld"]
    native = load(root / "native/native.json.gz")
    assert native["PairDeterministic"] and not native["Promoted"]
    assert len(native["Cases"]) == 3 and native["Cases"][1]["Frames"][-1]["ContactManifolds"] > 0
    model, fail = regression(root / "regression/model.trx.gz")
    reference, old = regression(root / "regression/base-model.trx.gz")
    controls, native_fail = regression(root / "regression/native-control.trx.gz")
    assert fail == old and model["passed"] == reference["passed"] + 2
    assert controls["passed"] == 20 and not native_fail
    historical, historical_failures = regression(root / "regression/historical.trx.gz")
    assert historical["failed"] == historical["total"] == 2
    assert all("C7B9E196" in text and "6959843E" in text for text in historical_failures.values())
    legacy = load(root / "regression/legacy-source.json")
    assert legacy["Base"] == legacy["Current"] == legacy["Lineage"][-1]["SHA256"]
    assert all(x == legacy["Lineage"][-2]["SHA256"] for x in legacy["Expected"].values())
    finished = [r for v in (sport, hs) for r in v["Discovery"] + v["Refined"] if r["First"]["Completed"]]
    finished.extend(r for r in anchor["Trials"] if r["First"]["Completed"])
    fresh = hh["Runs"][:20]
    timings = [r["FourLapSeconds"] for r in fresh if r["Full"]]
    return {"Baselines": len(base["rows"]), "Training": library_summary, "Selected": hb["Candidate"], "PrototypeTriage": bench["Candidate"],
            "Recommended": "Exact C with refine-10",
            "NominalCompletions": collections.Counter(r["Mode"] for r in bench["Runs"] + hb["Runs"] if r["Full"]),
            "Hybrid": {"Nominal": hb["Runs"], "DiscoveryUnique": hs["DiscoveryUnique"],
                       "RefinedUnique": hs["RefinedUnique"], "AnchoredUnique": anchor["Unique"],
                       "AnchoredCompletions": sum(r["First"]["Completed"] for r in anchor["Trials"]),
                       "Workload": hm["Jobs"]},
            "FreshCompleted": len(timings), "FreshMedianSeconds": statistics.median(timings) if timings else None,
            "FastestCompleted": min(finished, key=lambda x: x["First"]["Seconds"], default=None),
            "HighestCompleted": max(finished, key=lambda x: x["First"]["PeakKph"] or 0, default=None),
            "Model": model, "NativeControls": controls, "NativeNewRaceQualified": native["Promoted"]}


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("archive", type=Path)
    cli.add_argument("--seal", action="store_true")
    args = cli.parse_args()
    summary = verify(args.archive)
    if args.seal:
        write(args.archive / "summary.json", summary)
        write(args.archive / "manifest.json", manifest(args.archive))
    else:
        assert summary == load(args.archive / "summary.json")
        assert manifest(args.archive) == load(args.archive / "manifest.json")
    print("Verified", len(manifest(args.archive)), "files for", summary["Selected"])
