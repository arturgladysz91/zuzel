"""Verify the sealed Study 239 evidence and recompute its result counts."""
import argparse
from collections import Counter
import gzip
import hashlib
import json
from pathlib import Path


def read(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8") as handle:
            return json.load(handle)
    return json.loads(path.read_text(encoding="utf-8"))


def dump(path, obj):
    path.write_text(json.dumps(obj, indent=2, sort_keys=True) + "\n", encoding="utf-8", newline="\n")


def summarize(root):
    audit = Counter()
    stops = Counter()
    rows = 0
    for path in sorted((root / "audit").glob("*.gz")):
        data = read(path)
        for group in data["Dataset"]:
            for case in group["Rows"]:
                rows += 1
                stops[case["Stop"]] += 1
                if case["Stop"] != "R swept hard-part ground":
                    continue
                old = case["Failure"]
                if min(old["LastStatic"], old["RejectedStatic"], old["SampledMin"], old["TightGround"]) <= 0:
                    raise ValueError(f"Unqualified initial step in {case['Plan']['Id']}")
                audit["InitialCertified"] += 1
                corrected = case["Corrected"]
                if corrected["Stop"] == "R swept hard-part ground":
                    audit["LaterHardPartLimit"] += 1
                    audit["LaterRejectedEndpointAtOrBelowZero"] += corrected["Failure"]["RejectedStatic"] <= 0
    if rows != 640 or audit != {"InitialCertified": 488, "LaterHardPartLimit": 453, "LaterRejectedEndpointAtOrBelowZero": 445}:
        raise ValueError("Archived ground audit changed")

    trim = {}
    for path in sorted((root / "equilibria").glob("*.gz")):
        data = read(path)
        perturb = [p for cell in data for p in cell["Disturbances"]]
        trim[data[0]["Variant"]] = {"Rows": len(data), "OpenTwoSeconds": sum(r["Sustainable"] for r in data),
                                    "OpenSixSeconds": sum(bool(r.get("FreeSixSeconds") and r["FreeSixSeconds"]["Sustainable"]) for r in data),
                                    "FeedbackSixSeconds": sum(r["Feedback"]["Sustainable"] for r in data),
                                    "Perturbations": len(perturb), "FreeRecovered": sum(p["Free"]["Sustainable"] for p in perturb),
                                    "FeedbackRecovered": sum(p["Feedback"]["Sustainable"] for p in perturb)}
    if len(trim) != 5 or any(row["Rows"] != 48 for row in trim.values()):
        raise ValueError("Missing equilibrium cases")
    references = read(root / "references" / "reference-parity.json")
    if len(references["Exact"]) < 3 or len(references["Reduced"]) != 24:
        raise ValueError("Missing matched reference reproductions")
    knots = {}
    for path in sorted((root / "knots").glob("knots-*.json")):
        trial = read(path)
        ids = {x["CommandDigest"] for x in trial["Trials"]}
        if len(ids) != trial["Unique"] or len(ids) < 60 or len(trial["Parents"]) < 2:
            raise ValueError(f"Insufficient unique histories in {path}")
        knots[trial["Id"]] = {"Unique": len(ids), "Parents": len(trial["Parents"]),
                              "MaxAccepted": max(x["Accepted"] for x in trial["Trials"])}
    stages = read(root / "bands" / "speed-bands.json")["Stages"]
    if [(x["Kph"], x["Qualified"]) for x in stages] != [(45, True), (50, True), (60, True), (70, False)]:
        raise ValueError("Unexpected staged racing progression")

    circuits = []
    for path in sorted((root / "progress").glob("*.gz")):
        doc = read(path)
        r = doc["Receipt"]
        times = doc["LapTimes"]
        ends = [w["Score"]["Time"] for w in doc["Windows"]]
        if (not doc["CommandOnly"] or r["Ground"] <= 0 or r["Boundary"] < .50 or r["EndStation"] < r["Finish"]
                or not all(times) or len(times) != 4 or not all(ends) or len(ends) != 8):
            raise ValueError(f"Invalid circuit receipt {path}")
        circuits.append({"File": path.name, "Mesh": r["Mesh"], "Times": times, "Recoveries": ends,
                         "ReplayDigest": r["Digest"], "Boundary": r["Boundary"], "Ground": r["Ground"]})
    if len(circuits) != 9:
        raise ValueError("Missing independent root and mesh records")
    return {"Audit": dict(audit), "OriginalStops": dict(stops), "Equilibria": trim, "Offline": knots,
            "CertifiedBands": [x["Kph"] for x in stages if x["Qualified"]], "Circuits": circuits}


def manifest(root):
    items = {}
    for path in sorted(root.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            with path.open("rb") as handle:
                digest = hashlib.file_digest(handle, "sha256").hexdigest()
            items[path.relative_to(root).as_posix()] = {"Bytes": path.stat().st_size, "SHA256": digest}
    return items


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("data", type=Path)
    parser.add_argument("--seal", action="store_true")
    args = parser.parse_args()
    root = args.data
    analysis = summarize(root)
    if args.seal:
        dump(root / "analysis.json", analysis)
        dump(root / "manifest.json", manifest(root))
    elif analysis != read(root / "analysis.json") or manifest(root) != read(root / "manifest.json"):
        raise ValueError("The study package differs from the sealed evidence")
    print(f"{len(analysis['Circuits'])} circuit receipts; {analysis['Audit']['InitialCertified']} original swept refusals audited")


if __name__ == "__main__":
    main()
