"""Verify and seal the Study #233 experiment archive."""
import argparse
import gzip
import hashlib
import json
import statistics
from pathlib import Path

from verify219 import regression


def load(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8-sig") as stream:
            return json.load(stream)
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, content):
    path.write_text(json.dumps(content, indent=2, allow_nan=False) + "\n", encoding="utf-8", newline="\n")


def same(a, b):
    return all(a[k] == b[k] for k in ("Schedule", "States", "Dynamics", "End", "Steps"))


def manifest(root):
    hashes = {}
    for path in sorted(root.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            with path.open("rb") as stream:
                hashes[path.relative_to(root).as_posix()] = {
                    "Bytes": path.stat().st_size, "SHA256": hashlib.file_digest(stream, "sha256").hexdigest()
                }
    return hashes


def investigate(root):
    references = load(root / "baseline/baseline.json")["Runs"]
    pulses = load(root / "baseline/pulse-parity.json")
    assert len(references) == 14 and len(pulses) == 60
    for item in references + pulses:
        assert item["CommandOnly"] and same(item["Expected"], item["Actual"])
    sustain = load(root / "sustain/sustained.json")
    assert len(sustain) == 240
    assert len(list((root / "sustain").glob("*.json.gz"))) == len(sustain)
    mesh = load(root / "mesh/mesh.json.gz")
    assert len(mesh) == 5 and all(block[0]["StockExact"] for block in mesh)
    assert len(load(root / "mesh-lap/mesh-lap.json.gz")) == 4
    runtime = load(root / "runtime/runtime.json")
    assert runtime["Workers"] == 1 and runtime["ReactionSeconds216"] == .05
    assert runtime["TierExact"] and runtime["OptimizationExact"]
    follow_up = load(root / "fast-primary/runtime.json")
    assert follow_up["Workers"] == 1 and follow_up["ReactionSeconds216"] == .05
    assert follow_up["FeedbackSeconds"] == .022 and follow_up["ReferenceFeedbackSeconds"] == .033 and follow_up["RepeatExact"]
    repeat = load(root / "primary-repeat/runtime.json")
    assert repeat["FeedbackSeconds"] == .033 and repeat["RepeatExact"]
    reference_c = next(run for run in runtime["Results"] if run["Name"] == "C")
    assert all(same(run["Digest"], reference_c["Digest"]) for run in repeat["Results"])
    for directory, campaign in (("runtime", runtime), ("primary-repeat", repeat), ("fast-primary", follow_up)):
        for run in campaign["Results"]:
            proof = load(root / directory / (run["Name"] + "-runtime.json.gz"))
            assert proof["CommandOnly"] and same(proof["Tape"]["Expected"], proof["Replayed"])
            assert len(proof["Misses"]) == run["Timing"]["Missed50"]
    robust = load(root / "robust/robustness.json")
    freeze = load(root / "robust/freeze.json")
    assert len(freeze["Held"]) == 20 and len(robust) == 23 and all(x["Exact"] for x in robust)
    assert [r["trial"] for r in robust[:20]] == freeze["Held"]
    for item in robust:
        archive = load(root / "robust" / (item["trial"]["Name"] + ".json.gz"))
        assert archive["CommandOnly"] and archive["Tape"]["Expected"] == item["Digest"]
    racing = {}
    for directory, name in (("race", "racing"), ("recourse", "recourse")):
        data = load(root / directory / (name + ".json"))
        trials = data["Trials"]
        assert len(trials) == 60
        assert data["UniqueHistories"] == len({row["CommandDigest"] for row in trials})
        assert len(list((root / directory / "tapes").glob("*.json.gz"))) == 60
        assert all(r["Exact"] for r in trials)
        finished = [r for r in trials if r["Metrics"]["Completed"]]
        assert all(r["Metrics"]["Boundary"] >= .5 and r["Metrics"]["Ground"] > 0 for r in finished)
        racing[directory] = {
            "Attempts": len(trials), "Unique": data["UniqueHistories"], "Complete": len(finished),
            "Pairs": sum(bool(r.get("Second") and r["Second"]["Completed"]) for r in finished),
            "HighComplete": max(finished, key=lambda x: x["Metrics"]["PeakKph"] or 0, default=None),
            "FastComplete": min(finished, key=lambda x: x["Metrics"]["Seconds"], default=None),
            "PeakDiagnostic": max(trials, key=lambda x: x["Metrics"]["PeakKph"] or 0),
        }
    jobs = load(root / "multi/multi.json")
    assert not jobs["SharedWorld"] and jobs["LiveControllers"]
    single, serial, parallel = jobs["Jobs"]
    assert (single["Motorcycles"], serial["Workers"], parallel["Workers"]) == (1, 1, 4)
    assert len(serial["Runs"]) == len(parallel["Runs"]) == 4
    assert all(same(a["Digest"], b["Digest"]) for a, b in zip(serial["Runs"], parallel["Runs"], strict=True))
    control = load(root / "native/native-control.json")
    assert not control["ExperimentalPlant"] and len(control["Runs"]) == 4
    native, native_failures = regression(root / "regression/native-control.trx.gz")
    base, base_failures = regression(root / "regression/base-model.trx.gz")
    model, model_failures = regression(root / "regression/model.trx.gz")
    assert model_failures == base_failures and model["passed"] == base["passed"] + 2
    assert all("Box2D construction forbidden" in text for text in model_failures.values())
    partial, partial_failures = regression(root / "regression/exploratory-aborted.trx.gz")
    assert sum("Box2D construction forbidden" in text for text in partial_failures.values()) == 2
    legacy = load(root / "regression/legacy-source-check.json")
    assert legacy["Base"] == legacy["Current"] and all(value != legacy["Base"] for value in legacy["HistoricalExpected"].values())
    forecasts = {}
    for fname in ("matched-forecast.json", "stress-B-32.json", "stress-B-11.json", "stress-B-53.json"):
        forecast = load(root / "forecast" / fname)
        assert forecast["PredictorRejectsOnItsOwn"] == 0
        assert all(c["Bounded"]["Note"]["ForecastSteps"] <= 360 for c in forecast["Cases"])
        assert forecast["MissedViable"] == sum(c["MissedViable"] for c in forecast["Cases"])
        forecasts[fname] = {k: v for k, v in forecast.items() if k != "Cases"}
        forecasts[fname]["Count"] = len(forecast["Cases"])
    scores = [item["Time"] for item in robust[:20] if item["Full"]]
    return {"Baselines": len(references), "PulseReplays": len(pulses), "SustainedTrials": len(sustain),
            "Racing": racing, "FreshCompleted": len(scores),
            "FreshMedianSeconds": statistics.median(scores) if scores else None, "Skill": robust[20:],
            "ModelRegression": model, "NativeControlRegression": native, "NativeControlFailures": list(native_failures),
            "ExploratoryAbortedRegression": partial,
            "Forecast": forecasts, "PrimaryCampaigns":
                {str(c["FeedbackSeconds"]): [{k: run[k] for k in ("Name", "Complete", "Wall", "Timing")}
                                             for run in c["Results"]] for c in (repeat, follow_up)}}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    summary = investigate(args.root)
    if args.seal:
        write(args.root / "summary.json", summary)
        write(args.root / "manifest.json", manifest(args.root))
    else:
        assert load(args.root / "summary.json") == summary
        assert load(args.root / "manifest.json") == manifest(args.root)
    print(json.dumps({k: v for k, v in summary.items() if k not in ("Racing", "Skill")}, indent=2))
