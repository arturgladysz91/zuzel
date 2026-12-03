"""Extract comparable measured context from the repository's PGEE telemetry snapshot."""
import argparse
import csv
import json
import statistics
from pathlib import Path


def describe(rows, field):
    values = [float(row[field]) for row in rows if row[field]]
    cuts = statistics.quantiles(values, n=100, method="inclusive")
    return {"Count": len(values), "P10": cuts[9], "Median": statistics.median(values), "P90": cuts[89],
            "Min": min(values), "Max": max(values)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dataset", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    with args.dataset.open(encoding="utf-8-sig", newline="") as stream:
        clean = [row for row in csv.DictReader(stream) if row["clean_physics"] == "1"]
    torun = [row for row in clean if row["source_track_label"].strip().casefold() == "toruń"]
    metrics = ("max_speed_kph", "heat_time_s", "flying_lap_median_s")
    receipt = {"Definition": "Heat-level maxima and times from clean PGEE rider heats, without straight attribution",
               "All": {field: describe(clean, field) for field in metrics},
               "Torun": {field: describe(torun, field) for field in metrics}}
    args.output.write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
