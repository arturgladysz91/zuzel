"""Verify the frozen mechanical evidence and summarize Study 237."""
import argparse
from collections import Counter
import gzip
import hashlib
import json
import math
from pathlib import Path
import statistics
import xml.etree.ElementTree as ET


def load(path):
    opener = gzip.open if path.suffix == ".gz" else open
    with opener(path, "rt", encoding="utf-8-sig") as file:
        return json.load(file)


def store(path, data):
    path.write_text(json.dumps(data, indent=2, allow_nan=False) + "\n", encoding="utf-8")


def seal(root):
    hashes = {}
    for path in sorted(root.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            with path.open("rb") as file:
                hashes[path.relative_to(root).as_posix()] = hashlib.file_digest(file, "sha256").hexdigest()
    return hashes


def same_c(expected, actual):
    exact = ("States", "Schedule", "Dynamics", "Steps", "End", "Boundary", "Ground")
    assert all(expected[k] == actual[k] for k in exact)


def c_tape(tape):
    assert tape["Clock"]["StepTicks"] == 2_500_000_000 and len(tape["Schedule"]) == tape["Expected"]["Steps"]
    assert tape["Expected"]["Boundary"] >= .50 and tape["Expected"]["Ground"] > 0
    queue = tape["Tape"]
    assert all(a["Requested"] < b["Requested"] for a, b in zip(queue, queue[1:]))
    start = tape["Seed"]["State"]["Time"]
    assert all(abs(q["Time"] - q["Requested"] - .05) < 1e-8 for q in queue if q["Requested"] >= start - 1e-10)


def envelope_recheck(root, previous):
    e = load(previous / "envelope/envelope.json.gz")
    mass = e["Mass"]
    total = mass * 9.81 * e["EffectiveFriction"]
    theory = []
    profiles = []
    for line in e["Lines"]:
        xy = line["XY"]
        deltas = [(b["X"] - a["X"], b["Y"] - a["Y"]) for a, b in zip(xy, xy[1:])]
        lengths = [math.hypot(*p) for p in deltas]
        heads = [math.atan2(y, x) for x, y in deltas]
        diffs = [math.remainder(b - a, 2 * math.pi) for a, b in zip(heads, heads[1:])]
        reconstructed = [0] + [q / ((lengths[i] + lengths[i + 1]) / 2) for i, q in enumerate(diffs)] + [0]
        angle = sum(diffs)
        signed = max(abs(a - b) for a, b in zip(reconstructed, line["Curvature"]))
        assert max(signed, abs(line["HeadingRadians"] - angle)) < 1e-8
        q = next(x for x in line["Bounds"] if x["Assumptions"] == "optimistic")
        points = []
        for i, ds in enumerate(lengths):
            u, v = q["SpeedKph"][i] / 3.6, q["SpeedKph"][i + 1] / 3.6
            center = (line["Station"][i] + line["Station"][i + 1]) / 2
            if center < e["Window"]["Entry"] - 30 or center > e["Window"]["Apex"]:
                continue
            deceleration = mass * max(0, (u * u - v * v) / (2 * ds))
            passive = mass * (q["PassiveDeceleration"][i] + q["PassiveDeceleration"][i + 1]) / 2
            reserve = (q["LongitudinalAvailable"][i] + q["LongitudinalAvailable"][i + 1]) / 2
            excess = max(0, deceleration - passive)
            points.append({"Station": center, "SpeedKph": (u + v) * 1.8, "NetDecelN": deceleration,
                           "PassiveCoastN": passive, "AddedDissipationN": excess, "RemainingTyreN": reserve,
                           "Curvature": (reconstructed[i] + reconstructed[i + 1]) / 2, "Meters": ds})
        finite = [q for q in points if q["RemainingTyreN"] > 100 and q["AddedDissipationN"] > 0]
        theory.append({"Id": line["Id"], "Heading": angle, "MaxSignedCurvatureError": signed,
                       "PeakNetDecelN": max(q["NetDecelN"] for q in points),
                       "PeakAddedDissipationN": max(q["AddedDissipationN"] for q in points),
                       "AddedDissipationJ": sum(q["AddedDissipationN"] * q["Meters"] for q in points),
                       "PeakReserveFraction": max(q["AddedDissipationN"] / q["RemainingTyreN"] for q in finite)})
        if line["Id"] in ("line-02", "line-11", "line-35"):
            profiles.append({"Id": line["Id"], "Samples": points})

    c_archive = load(previous / "exact/B-root/B-root-2-08.json.gz")
    c_link = load(root / "exit/refine/A-0.json.gz")
    x = load(root / "exit/forks.json.gz")
    r_case = load(root / "rotation/established-powered-slide.json.gz")
    r = next(y for y in r_case["Compare"] if y["Row"]["Variant"] == "R2-boot")
    actual = []
    for name, points, lo, hi in (
            ("B-root-2-08", c_archive["Profile"], e["Window"]["Entry"] - 30, e["Window"]["Apex"]),
            ("A-0 next bend", c_link["Profile"], x["Second"]["Entry"] - 30, x["Second"]["Apex"]),
            ("R2-boot powered-slide slice", r["Samples"], -1e6, 1e6)):
        points = [q for q in points if lo <= q["Station"] <= hi]
        values = []
        for q in points:
            u = q["Kph"] / 3.6
            # This is net path-tangent acceleration, inclusive of calibrated resistance.
            decel = max(0, -mass * q["Along"])
            fy = mass * u * u * q["Curvature"]
            reserve = math.sqrt(max(0, total * total - fy * fy))
            drag = 40 + .20 * u * u
            values.append({"Station": q["Station"], "SpeedKph": q["Kph"], "NetDecelN": decel, "DragN": drag,
                           "RemainingTyreN": reserve, "NetInwardN": fy, "Drive": q["Drive"],
                           "Curvature": q["Curvature"], "Step": q["Step"]})
        note = {"Case": name, "PeakNetDecelN": max(q["NetDecelN"] for q in values),
                "PeakInwardN": max(abs(q["NetInwardN"]) for q in values),
                "PeakNetDecelOverTyreReserve": max((q["NetDecelN"] / q["RemainingTyreN"]
                                                     for q in values if q["NetDecelN"] > 0 and q["RemainingTyreN"] > 100), default=0),
                "Samples": values}
        actual.append(note)
    return {"FlatForceCircleN": total, "HypotheticalBankPreserved": True,
            "Theoretical": theory, "TheoreticalProfiles": profiles, "Actual": actual}


def verify(root, previous):
    refs = load(root / "exit/references.json")
    assert {q["Id"] for q in refs} == {"C-nominal", "B-100-0", "B-root-2-08", "prior-exit-2-16", "limit-17-875"}
    for row in refs:
        assert row["Exact"] and row["CommandOnly"]
        same_c(row["Expected"], row["Replayed"])
    forks = load(root / "exit/forks.json.gz")
    assert len(forks["Main"]) == len(forks["Old"]) == len(forks["BeforeNewAction"]) == 6
    for row, deadline in zip(forks["Main"], forks["BeforeNewAction"]):
        assert row["AtRequest"] == deadline["Anchor"]
        assert abs(row["AtRequest"]["State"]["Time"] + .05 - deadline["EarliestPossibleActivation"]) < 1e-8
        assert abs(row["Width"]["OuterMeters"] + row["Width"]["InnerMeters"] - row["Width"]["WidthMeters"]) < 1e-9
    witness = load(previous.parent / "speedway231/witness/limit-17-875.sweeps.json.gz")
    base = next(r for r in refs if r["Id"] == "limit-17-875")
    same_c(base["Expected"], witness["Replayed"])
    accepted = witness["Accepted"]

    def time_at(marker):
        k = next(i for i, x in enumerate(accepted) if x["Station"] >= marker)
        a = accepted[k - 1]
        b = accepted[k]
        t = (marker - a["Station"]) / (b["Station"] - a["Station"])
        return a["After"]["Time"] + t * (b["After"]["Time"] - a["After"]["Time"])

    stock = {"CommonStationSeconds": time_at(forks["Second"]["Finish"]) - time_at(forks["First"]["Start"]),
             "SamePhysicalConfiguration": False, "First": base["First"], "Second": base["Second"]}
    forking = []
    for loc in ("exit/refine", "exit/B", "exit/C", "exit/D", "settled"):
        folder = root / loc
        q = load(folder / "trials.json")
        assert q["Unique"] == len(q["Trials"])
        for name in q["Archived"]:
            row = load(folder / (name + ".json.gz"))
            assert row["CommandOnly"]
            c_tape(row["Tape"])
            same_c(row["Tape"]["Expected"], row["Replayed"])
        rows = q["Trials"]
        legal = [t for t in rows if t["Second"]["Completed"]]
        forking.append({"Group": loc, "Proposed": q["Proposals"], "Unique": q["Unique"], "Complete": len(legal),
                        "Qualified": {str(v): sum((e["Second"]["PeakKph"] or 0) > v for e in legal)
                                      for v in (105, 110, 115, 120)},
                        "Fastest": min(legal, key=lambda x: x["LinkedSeconds"], default=None),
                        "Peak": max(rows, key=lambda x: x["Second"]["PeakKph"] or 0),
                        "Stops": dict(Counter(x["Stop"] for x in rows))})

    ref = load(previous / "reduced/matched-mechanics.json.gz")["Validation"]
    ref_r0 = {q["Name"]: {r["Mesh"]: r["Digest"] for r in q["R"]} for q in ref}
    report = load(root / "mechanics/mechanical-results.json")
    assert len(report["Cases"]) == 25
    cohort = {}
    for case in report["Cases"]:
        path = root / "mechanics" / (case["Id"] + ".json.gz")
        m = load(path)
        assert m["C"]["Exact"] and m["C"]["CommandOnly"]
        c_tape(m["Tape"])
        same_c(m["Tape"]["Expected"], m["C"]["Replayed"])
        assert m["C"]["Snapshot"]["RoundTripError"] < 1e-10
        for variant in m["Variants"]:
            assert variant["Name"] == "R0" or max(variant[k] for k in
                ("PositionError", "AngularVelocityError", "FrontVelocityError", "RearVelocityError")) < 1e-9
            assert len(variant["Receipts"]) == 3
            for r in variant["Receipts"]:
                row = r["Row"]
                assert r["CommandOnly"] and row["Digest"] == r["Replayed"]
                assert r["MinimumBoundary"] >= .50 and r["MinimumGround"] > 0
                if variant["Name"] == "R0" and m["Id"] in ref_r0:
                    assert ref_r0[m["Id"]][row["Mesh"]] == row["Digest"]
            cohort.setdefault(variant["Name"], []).append(variant["Receipts"][1]["Row"])

    runtimes = {}
    for source in ("mechanics", "cost"):
        runs = load(root / source / "same-host.json.gz")["Workloads"]
        for run in runs:
            if "C" not in run:
                continue
            assert run["AllAccepted"]
            result = {"Accepted": run["Accepted"], "Repetitions": run["Repetitions"],
                      "CPU-C": sum(q["TotalCpu"] for q in run["C"]),
                      "Bytes-C": sum(q["Allocated"] for q in run["C"]),
                      "R": {}}
            for r in run["R"]:
                reps = r["Repetitions"]
                assert len(reps) == run["Repetitions"] and len({q["Digest"] for q in reps}) == 1
                name = r["Name"] + "/" + str(r["Mesh"])
                result["R"][name] = {field: sum(q["Cost"][field] for q in reps) for field in
                                     ("PlantWall", "GeometryWall", "TotalCpu", "Allocated", "Steps")}
            runtimes[source + "/" + run["Id"]] = result

    ablations = load(root / "rotation/isolated-coupling.json")
    for test in ablations["Cases"]:
        for row in test["Rows"]:
            assert row["Exact"] and row["CommandOnly"] and row["Digest"] == row["Replayed"]
    for row in load(root / "rotation/coupled-boot-mesh.json"):
        for mesh in row["Rows"]:
            assert mesh["CommandOnly"] and mesh["Digest"] == mesh["Replayed"]

    report = ET.parse(root / "regression/model.trx")
    counts = dict(Counter(x.attrib["outcome"] for x in report.findall(".//{*}UnitTestResult")))
    assert counts == {"Passed": 74, "Failed": 10}
    return {"References": len(refs), "Linked": forking, "HistoricalStock": stock, "R0FrozenReplays": len(ref_r0) * 3,
            "Mechanics": {k: {"Cases": len(v), "Full": sum(x["Complete"] for x in v),
                               "MedianRollErrorDegrees": statistics.median(x["Errors"]["Roll"]["Maximum"] * 180 / math.pi for x in v)}
                          for k, v in cohort.items()}, "Benchmarks": runtimes, "Regression": counts}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--previous", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    prior = args.previous or args.root.parent / "speedway236"
    data = verify(args.root, prior)
    physics = envelope_recheck(args.root, prior)
    if args.seal:
        store(args.root / "analysis.json", data)
        store(args.root / "envelope-recheck.json", physics)
        store(args.root / "manifest.json", seal(args.root))
    else:
        assert load(args.root / "analysis.json") == data
        assert load(args.root / "envelope-recheck.json") == physics
        assert load(args.root / "manifest.json") == seal(args.root)
    for result in data["Linked"]:
        print(result["Group"], result["Unique"], "unique", result["Complete"], "complete",
              "peak", result["Peak"]["Second"]["PeakKph"])
