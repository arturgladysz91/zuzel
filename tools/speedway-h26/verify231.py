"""Summarize measured Study #231 evidence and verify the checksum manifest."""

import argparse
import json
import math
from collections import defaultdict
from pathlib import Path

from verify229 import load, manifest, verify_tape


def store(path, value):
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8", newline="\n")


def reference_comparison(data):
    base = load(data / "speedway230/screen/recovery-21.json.gz")
    low = load(data / "speedway230/refine/settled-E-free-line-75-0.json.gz")
    radius = load(data / "speedway230/refine/settled-C-radius-75-2.json.gz")

    def segments(file):
        w = file["First"]
        cells = defaultdict(lambda: [0., 0.])
        heading = [0., 0.]
        curvature = [0., 0.]
        for a,b in zip(file["Profile"], file["Profile"][1:]):
            station = .5 * (a["Station"] + b["Station"])
            if not w["Entry"] <= station <= w["NextExit"]:
                continue
            n = int((station - w["Entry"]) / ((w["NextExit"] - w["Entry"]) / 3))
            speed_bin = 5 * int(.5 * (a["Kph"] + b["Kph"]) / 5)
            distance = math.hypot(b["X"] - a["X"], b["Y"] - a["Y"])
            work = sum((a[k] + b[k]) * .5 for k in ("FrontSlipWatts", "RearLateralWatts", "RearLongitudinalWatts")) * (b["Time"] - a["Time"])
            cells[(n, speed_bin)][0] += distance
            cells[(n, speed_bin)][1] += work
            early = 0 if station <= w["Entry"] + 20 else 1
            heading[early] += math.remainder(b["VelocityHeading"] - a["VelocityHeading"], 2 * math.pi) * 180 / math.pi
            curvature[early] = max(curvature[early], abs(a["Curvature"]), abs(b["Curvature"]))
        return cells, heading, curvature

    r21, r_heading, r_curve = segments(base)
    e, e_heading, e_curve = segments(low)
    _, c_heading, c_curve = segments(radius)
    common = [key for key in r21.keys() & e.keys() if min(r21[key][0], e[key][0]) >= 2.0]
    dist = sum(r21[key][0] for key in common)
    return {"BendDistanceRecovery21": sum(v[0] for v in r21.values()), "MatchedRecovery21Distance": dist,
            "Recovery21JoulesPerMetre": sum(r21[key][1] for key in common) / dist,
            "SpeedAndPhaseStandardizedEJoulesPerMetre": sum(r21[key][0] * e[key][1] / e[key][0] for key in common) / dist,
            "MatchedStrata": [{"Third": n + 1, "SpeedBinKph": speed, "Recovery21": r21[(n, speed)], "E": e[(n, speed)]}
                              for n,speed in sorted(common)],
            "Recovery21HeadingDegrees": r_heading, "Recovery21PeakCurvature": r_curve,
            "EHeadingDegrees": e_heading, "EPeakCurvature": e_curve,
            "CRadiusHeadingDegrees": c_heading, "CRadiusPeakCurvature": c_curve,
            "Interpretation": "Sampled speed-and-phase standardization within shared bins, not a causal isolation. C-radius late metrics end at refusal."}


def verify(root):
    refs = {"recovery-21", "limit-17-855", "limit-17-875", "settled-E-free-line-75-0", "isolated-turn-03", "focused-925-0",
            "settled-C-radius-75-2", "settled-E-free-line-75-2", "repeat-isolated-turn-03"}
    assert {p.name.removesuffix(".verified.json") for p in (root / "references").glob("*.verified.json")} == refs
    assert all(load(p)["Exact"] and load(p)["CommandOnly"] for p in (root / "references").glob("*.verified.json"))
    witness = {p.name.removesuffix(".sweeps.json.gz"): load(p) for p in (root / "witness").glob("*.sweeps.json.gz")}
    assert {"recovery-21", "limit-17-855"} <= set(witness)
    for row in witness.values():
        assert row["Exact"] and row["CommandOnly"]
        assert len(row["Accepted"]) == row["Replayed"]["Steps"]
        assert row["Accepted"][-1]["After"] == row["Replayed"]["End"]["State"]
    output = {}
    for folder, count in (("corridor", 64), ("plateau", 64), ("held", 60), ("turn", 60), ("hybrid", 60), ("speed", 60)):
        trials = load(root / folder / "results.json")
        assert len(trials) == count and len({r["Id"] for r in trials}) == count
        for row in trials:
            archive = load(root / folder / (row["Id"] + ".json.gz"))
            assert archive["Result"] == row and archive["Tape"]["Seed"] == row["Root"]
            verify_tape(archive["Tape"])
            if row["Id"] in witness:
                assert witness[row["Id"]]["Replayed"]["Dynamics"] == archive["Tape"]["Expected"]["Dynamics"]
            assert len(archive["Ranges"]) == len(row["Arcs"]) == len(row["Corridors"])
            assert all(a["Time"] < b["Time"] for a,b in zip(archive["Profile"], archive["Profile"][1:]))
            for arc in row["Arcs"]:
                if arc["Completed"]:
                    assert arc["Boundary"] >= .5 and arc["Ground"] > 0
        count_speeds = lambda r: sum(a["Completed"] and a["PeakKph"] is not None and a["PeakKph"] > 100 for a in r["Arcs"])
        halls = [(r["Id"], c) for r in trials for c in r["Corridors"]]
        longest = max(halls, key=lambda x: x[1]["AccelerationMeters"])
        output[folder] = {"Trials": len(trials), "Complete": sum(r["Arcs"][-1]["Completed"] for r in trials),
                          "InitialComplete": sum(r["First"]["Completed"] for r in trials),
                          "MaxCompleteFastStraights": max(map(count_speeds, trials)),
                          "MaxAccelerationMeters": longest[1]["AccelerationMeters"], "LongestId": longest[0],
                          "Aligned": sum(r["Corridors"][-1]["Alignment"] is not None for r in trials),
                          "ForecastRefusals": sum(r["ForecastRefusal"] for r in trials)}
    return output


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    result = verify(args.root)
    analysis = reference_comparison(args.root.parent)
    print(json.dumps({"Trials": result, "ReferenceComparison": analysis}, indent=2))
    if args.seal:
        store(args.root / "coverage.json", result)
        store(args.root / "reference-comparison.json", analysis)
        store(args.root / "manifest.json", manifest(args.root))
    else:
        assert load(args.root / "coverage.json") == result
        assert load(args.root / "reference-comparison.json") == analysis
        assert load(args.root / "manifest.json") == manifest(args.root)
