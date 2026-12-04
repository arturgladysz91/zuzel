"""Validate Study 236 archives and summarize the model/controller comparison."""
import argparse
from collections import Counter
import gzip
import hashlib
import json
from pathlib import Path
import statistics
import xml.etree.ElementTree as ET


def load(path):
    opener = gzip.open if path.suffix == ".gz" else open
    with opener(path, "rt", encoding="utf-8-sig") as file:
        return json.load(file)


def store(path, data):
    path.write_text(json.dumps(data, indent=2, allow_nan=False) + "\n", encoding="utf-8")


def manifest(root):
    result = {}
    for path in sorted(root.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            with path.open("rb") as file:
                result[path.relative_to(root).as_posix()] = hashlib.file_digest(file, "sha256").hexdigest()
    return result


def same_physics(a, b):
    fields = ("Schedule", "States", "Dynamics", "Steps", "End", "Boundary", "Ground")
    assert all(a[k] == b[k] for k in fields)


def command_history(commands, seed):
    after = [q for q in commands if q["Requested"] >= seed - 1e-10]
    assert all(a["Requested"] < b["Requested"] for a, b in zip(commands, commands[1:]))
    assert all(abs(q["Time"] - q["Requested"] - .05) <= 1e-8 for q in after)


def exact_tape(tape):
    assert tape["Clock"]["StepTicks"] == 2_500_000_000
    command_history(tape["Tape"], tape["Seed"]["State"]["Time"])
    digest = tape["Expected"]
    assert digest["Boundary"] >= .50 and digest["Ground"] > 0
    assert digest["Steps"] == len(tape["Schedule"])


def phrase_stats(numbers):
    return {"Min": min(numbers), "Median": statistics.median(numbers), "Max": max(numbers)}


def verify(root):
    references = load(root / "references/references.json")
    assert len({c["Id"] for c in references["Cases"]}) == 22
    for case in references["Cases"]:
        assert case["Exact"] and case["CommandOnly"]
        same_physics(case["Expected"], case["Actual"])
    assert [a["Band"] for a in references["HighSpeedRoots"]] == [110, 120]
    geom = load(root / "references/geometry-audit.json.gz")
    for run in geom["Samples"]:
        for s in run["Samples"]:
            p = s["Measurement"]
            assert abs(p["InnerMeters"] + p["OuterMeters"] - p["WidthMeters"]) < 1e-9
            assert p["Fraction"] == s["Legacy230"]
            assert abs(p["Fraction"] - s["Legacy235"] - 1 / p["WidthMeters"]) < 1e-9
            assert s["SweptOuter"] <= s["Outer"] + 1e-9

    theoretical = load(root / "envelope/envelope.json.gz")
    assert len(theoretical["Lines"]) == 36
    for line in theoretical["Lines"]:
        assert line["Clearance"] >= .5 and .5 < line["HeadingRadians"] < 6
        assert all(len(line[k]) == len(line["Station"]) for k in ("XY", "Curvature"))
        assert all(b > a for a, b in zip(line["Station"], line["Station"][1:]))
        for option in line["Bounds"]:
            assert all(len(option[k]) == len(line["Station"]) for k in
                       ("SpeedKph", "InwardForce", "LongitudinalAvailable", "PassiveDeceleration"))
    names = [b["Assumptions"] for b in theoretical["Lines"][0]["Bounds"]]
    bounds = {}
    for name in names:
        rows = [(line["Id"], next(b for b in line["Bounds"] if b["Assumptions"] == name))
                for line in theoretical["Lines"]]
        bounds[name] = {key: phrase_stats([row[key] for _, row in rows]) for key in
                        ("StraightPeakKph", "EntryKph", "MinimumBendKph", "ExitKph", "Plus22Kph",
                         "TimeSeconds", "EntryDissipationJoules", "NaturalEntryLossJoules")}
        bounds[name]["Fastest"] = min(rows, key=lambda x: x[1]["TimeSeconds"])[0]

    exact = {}
    for stage in ("exact", "targeted", "outside"):
        search = sorted((root / stage).glob("*/trials.json")) if stage != "outside" else [root / "outside/trials.json"]
        for file in search:
            d = load(file)
            rows = d["Trials"]
            assert d["Unique"] == len(rows) == len({x["Commands"] for x in rows})
            name_of = lambda row: (row.get("Id") or row["Tune"]["Id"])
            by_id = {name_of(row): row for row in rows}
            for id in d["Archived"]:
                archive = load(file.parent / (id + ".json.gz"))
                assert archive["CommandOnly"] and archive["Tape"]["Seed"] == d["Root"]
                exact_tape(archive["Tape"])
                same_physics(archive["Tape"]["Expected"], archive["Replayed"])
                assert archive["Row"]["Commands"] == by_id[id]["Commands"]
            metric = lambda row: row["First"] if "First" in row else row["Metrics"]
            complete = [row for row in rows if metric(row)["Completed"]]
            fastest = min(complete, key=lambda row: metric(row)["Seconds"], default=None)
            highest = max(rows, key=lambda row: metric(row)["PeakKph"] or 0)
            accepted = lambda row: row.get("Elapsed", row.get("Seconds", row.get("Score", {}).get("AcceptedSeconds", 0)))
            id_of = lambda row: None if row is None else name_of(row)
            exact[file.parent.name] = {"Unique": d["Unique"], "CompleteFirst": len(complete),
                "CompleteAll": sum(all(x["Completed"] for x in row.get("Windows", [metric(row)])) for row in rows),
                "ReachedTime": {str(h): sum(accepted(row) >= h - 1e-8 for row in rows) for h in (.5, 1, 2)},
                "Peak": metric(highest)["PeakKph"], "Highest": id_of(highest),
                "HighestCompletePeak": max((metric(row)["PeakKph"] or 0 for row in complete), default=0),
                "Fastest": id_of(fastest), "FastestTime": None if fastest is None else metric(fastest)["Seconds"],
                "Stops": dict(Counter(metric(x)["Stop"] for x in rows))}
            if stage == "outside":
                exact[file.parent.name]["MaximumCorridor"] = max(x["Score"]["Corridor"] for x in rows)
                exact[file.parent.name]["MaxStraightFraction"] = max(x["MaxStraightFraction"] for x in rows)

    model = load(root / "reduced/matched-mechanics.json.gz")["Validation"]
    assert len(model) == 18
    paired = []
    for case in model:
        exact_tape(case["C"]["Tape"])
        assert case["C"]["Exact"] and case["C"]["CommandOnly"]
        assert [x["Mesh"] for x in case["R"]] == [.005, .010, .020]
        assert all(x["Exact"] and x["CommandOnly"] for x in case["R"])
        states = [x["State"] for x in case["R"]]
        sampled = states[1]
        paired.append({"Name": case["Name"], "C": case["C"]["State"], "R": sampled,
                       "SameFullInterval": min(sampled["Elapsed"], case["C"]["State"]["Elapsed"]) >= case["Seconds"] - 1e-8,
                       "RAllMeshesComplete": all(x["Elapsed"] >= case["Seconds"] - 1e-8 for x in states),
                       "RMeshSpeedSpread": max(x["Kph"] for x in states) - min(x["Kph"] for x in states)})
    r_feedback = load(root / "reduced/feedback.json")
    r_direct = load(root / "reduced/direct.json")
    assert len(r_feedback["Trials"]) == 36 and r_direct["Proposals"] == 60
    assert r_direct["Unique"] == len(r_direct["Results"])
    for file in (root / "reduced").glob("R-*.json.gz"):
        proof = load(file)
        assert proof["CommandOnly"] and proof["Row"]["Exact"] and proof["Replayed"] == proof["Row"]["Digest"]
        command_history(proof["Tape"], proof["Initial"]["Time"])
        assert proof["Row"]["Score"]["Ground"] > 0 and proof["Row"]["Score"]["Boundary"] >= .50
    times = load(root / "reduced/same-host-cost.json")
    assert times["AllCompleted"] and times["Repetitions"] == len(times["C"]) == len(times["R"])
    assert times["CExact"] and times["RExact"]
    live = load(root / "runtime/matched-live.json.gz")
    assert all(live[x]["CommandOnly"] and live[x]["Exact"] for x in ("A", "C"))
    exact_tape(live["A"]["Tape"])
    command_history(live["C"]["Tape"], live["C"]["r0"]["Time"])
    hold = load(root / "runtime/independent-rolling-checks.json.gz")
    assert len(hold["Summary"]) == 4 and max(x["StartKph"] for x in hold["Summary"]) == 130
    for x in hold["Summary"]:
        exact_tape(x["C"]["Tape"])
        assert x["C"]["CommandOnly"] and x["R"]["Exact"] and x["R"]["CommandOnly"]
    report = ET.parse(root / "regression/model.trx")
    counts = dict(Counter(x.attrib["outcome"] for x in report.findall(".//{*}UnitTestResult")))
    assert counts == {"Passed": 70, "Failed": 10}
    return {"References": len(references["Cases"]), "Envelope": bounds, "ExactSearch": exact,
        "Comparison": {"RFeedbackComplete": sum(x["Score"]["Time"] is not None for x in r_feedback["Trials"]),
                       "RFeedbackDistance": max(x["Score"]["ReachedStation"] for x in r_feedback["Trials"]),
                       "RDirectComplete": sum(x["Score"]["Time"] is not None for x in r_direct["Results"]),
                       "RDirectDistance": max(x["Score"]["ReachedStation"] for x in r_direct["Results"]),
                       "CFullLive": live["A"]["Score"], "RFullLive": live["C"]["Score"]},
        "Validation": paired,
        "SameHostCost": {kind: {k: sum(q[k] for q in times[kind]) for k in fields} for kind, fields in (
            ("C", ("PlantAndGeometryCpu", "TotalCpu", "Wall", "AllocatedBytes", "Steps")),
            ("R", ("PlantCpu", "GeometryCpu", "TotalCpu", "PlantWall", "GeometryWall", "Wall", "Allocated", "Steps")))},
        "Regression": counts}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    measured = verify(args.root)
    if args.seal:
        store(args.root / "analysis.json", measured)
        store(args.root / "manifest.json", manifest(args.root))
    else:
        assert load(args.root / "analysis.json") == measured
        assert load(args.root / "manifest.json") == manifest(args.root)
    print(json.dumps(measured["ExactSearch"], indent=2))
