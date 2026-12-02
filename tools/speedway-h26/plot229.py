"""Render executed H48-S MODEL positions, speeds and active Drive."""

import argparse
import gzip
import json
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt


def load(path):
    open_file = gzip.open if path.suffix == ".gz" else open
    with open_file(path, "rt", encoding="utf-8-sig") as stream:
        return json.load(stream)


def plot(root, output):
    audit = {row["Name"]: row for row in load(root / "audit/whole-maneuver-energy.json")}
    window = audit["recovery-01"]["Window"]
    completed = [(folder, row) for folder in ("extension", "followup", "limit")
                 for row in load(root / folder / "linked.json") if row["Second"]["Completed"]]
    directory, fastest = min(completed, key=lambda item: item[1]["Second"]["Seconds"])
    high_directory, highest = max(completed, key=lambda item: item[1]["Second"]["PeakKph"])
    trim = load(root / "refine/refinements.json")
    trim_completions = [row for row in trim if row["Metrics"]["Completed"]]
    curves = [
        ("Matched linked control", "#61656b", root / "references/linked-41.json.gz"),
        ("Recovery-01", "#226fa0", root / "references/recovery-01.json.gz"),
        ("Recovery-21", "#a84e00", root / "references/recovery-21.json.gz"),
        ("Fastest complete two-straight run", "#07734f", root / directory / (fastest["Plan"]["Id"] + ".json.gz")),
    ]
    if highest != fastest:
        curves.append(("Highest complete second peak", "#804494", root / high_directory / (highest["Plan"]["Id"] + ".json.gz")))
    if trim_completions:
        best = min(trim_completions, key=lambda row: row["Metrics"]["Seconds"])
        curves.append(("Fastest completed trim", "#804494", root / "refine" / (best["Id"] + ".json.gz")))
    fig = plt.figure(figsize=(12, 8), layout="constrained")
    grid = fig.add_gridspec(2, 2, width_ratios=(1.03, 1.17))
    xy = fig.add_subplot(grid[:, 0])
    speed = fig.add_subplot(grid[0, 1])
    drive = fig.add_subplot(grid[1, 1], sharex=speed)
    for label, colour, file in curves:
        rows = load(file)["Profile"]
        station = [row["Station"] - window["Exit"] for row in rows]
        xy.plot([r["X"] for r in rows], [r["Y"] for r in rows], color=colour, lw=1.4, label=label)
        speed.plot(station, [r["Kph"] for r in rows], color=colour, lw=1.4)
        drive.plot(station, [r["Drive"] * 100 for r in rows], color=colour, lw=1.3, drawstyle="steps-post")
    xy.set(title="Actual trajectory", xlabel="X (m)", ylabel="Y (m)", aspect="equal")
    xy.legend(frameon=False, loc="upper center", bbox_to_anchor=(.5, -.14), fontsize=9)
    speed.set(title="Speed along the executed route", ylabel="Speed (km/h)")
    speed.axhline(100, color="#7b838d", lw=.9, ls="--")
    drive.set(title="Actual active Drive", ylabel="Drive (%)", xlabel="Station relative to first exit (m)", ylim=(-4, 104))
    for axis in (speed, drive):
        straight = window["Entry"] - window["Exit"]
        half_lap = window["NextExit"] - window["Exit"]
        for marker in (0, straight, half_lap, half_lap + straight):
            axis.axvline(marker, color="#a6acb4", lw=.7, ls=":")
    for axis in (xy, speed, drive):
        axis.spines[["right", "top"]].set_visible(False)
        axis.grid(alpha=.18)
    fig.suptitle("Study #229  |  Stock spatial MODEL", fontsize=15, fontweight="bold")
    fig.savefig(output, dpi=170)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plot(args.root, args.output)
