"""Render H47-H reproducible force and trajectory comparisons."""
import argparse
import gzip
import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np


def load(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8-sig") as stream:
            return json.load(stream)
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, value):
    path.write_text(json.dumps(value, indent=2, allow_nan=False) + "\n", encoding="utf-8", newline="\n")


def columns(rows):
    return {key: np.asarray([r[key] for r in rows]) for key in rows[0] if isinstance(rows[0][key], (int, float))}


def forces(out):
    data = load(out / "force-envelope.json")
    good = [x for x in data["Cases"] if x["Along"] is not None and x["ActiveSeconds"] >= .15]
    fig, axes = plt.subplots(1, 2, figsize=(12, 4.9), layout="constrained")
    for drive, color in zip((0, .33, .67, 1), plt.get_cmap("tab10").colors, strict=False):
        rows = [x for x in good if x["Drive"] == drive]
        axes[0].scatter([x["StartKph"] for x in rows], [x["Along"] for x in rows], c=[color], s=18, alpha=.7,
                        label=f"Drive {100 * drive:g}%")
        axes[1].scatter([abs(x["Curvature"]) for x in rows], [x["Along"] for x in rows], c=[color], s=18, alpha=.7)
    axes[0].axhline(-3.52, color="#444444", ls="--", lw=.9, label="Inherited 3.52 m/s² coast assumption")
    for ax, label in zip(axes, ("Reached speed before pulse (km/h)", "Absolute velocity-path curvature (1/m)"), strict=True):
        ax.set(xlabel=label, ylabel="Measured longitudinal acceleration (m/s²)")
        ax.grid(alpha=.22)
    axes[0].legend(frameon=False, loc="best")
    fig.suptitle("H47-H force envelope from matched physically reached states")
    fig.savefig(out / "measured-force-envelope.png", dpi=150)
    plt.close(fig)


def stages(out, track):
    turn, whole = (load(out / f"{name}.json")["Results"] for name in ("turn-in", "whole"))
    comparison = {}
    for label, study in (("turn-in", turn), ("whole", whole)):
        complete = [x for x in study if x["Metrics"]["Completed"]]
        peak = [x for x in study if x["Metrics"]["PeakKph"] is not None]
        comparison[label] = {"Tests": len(study), "Complete": len(complete),
                             "HighestComplete": max(complete, key=lambda x: x["Metrics"]["PeakKph"] or 0, default=None),
                             "PeakDiagnostic": max(peak, key=lambda x: x["Metrics"]["PeakKph"], default=None),
                             "Sources": {name: {"Fastest": min((x for x in complete if x["Source"] == name),
                                                               key=lambda x: x["Metrics"]["Seconds"], default=None),
                                                "Count": sum(x["Source"] == name for x in study)}
                                         for name in sorted({x["Source"] for x in study})}}
    write(out / "comparison.json", comparison)
    baseline = load(out / "apex-onset-30-reference.json.gz")["Profile"]
    paths = [("#227 C onset-30", baseline, 416.1681249141693)]
    chosen = {}
    for name in ("whole", "turn-in"):
        selected = comparison[name]
        if selected["HighestComplete"] is not None:
            row = selected["HighestComplete"]
            chosen[row["Plan"]["Id"]] = row
        if selected["PeakDiagnostic"] is not None:
            row = selected["PeakDiagnostic"]
            if (out / f"{row['Plan']['Id']}-replay.json.gz").exists():
                chosen[row["Plan"]["Id"]] = row
    seed = comparison["whole"]["Sources"].get("matched prior apex", {}).get("Fastest")
    if seed is not None:
        chosen[seed["Plan"]["Id"]] = seed
    for name, row in chosen.items():
        archive = load(out / f"{name}-replay.json.gz")
        paths.append((f"{name} · {'complete' if row['Metrics']['Completed'] else 'stopped'}", archive["Profile"], row["Window"]["Exit"]))

    roads = columns(load(track)["Geometry"])
    fig, axes = plt.subplots(2, 2, figsize=(13, 9), layout="constrained")
    xy, speeds, loading, rotation = axes.flat
    for side in ("Inner", "Outer"):
        xy.plot(roads[side+"X"], roads[side+"Y"], lw=.75, color="#888888")
    for j, (name, path, exit_station) in enumerate(paths):
        row = columns(path)
        color = plt.get_cmap("tab10")(j)
        xy.plot(row["X"], row["Y"], lw=1.5, color=color, label=name)
        x = row["Station"] - exit_station
        speeds.plot(x, row["Kph"], lw=1.4, color=color)
        loading.plot(x, row["Front"], lw=1.1, color=color)
        rotation.plot(x, row["Roll"], lw=1.1, color=color)
        rotation.plot(x, row["Beta"], lw=.8, color=color, ls="--")
    xy.set(xlabel="Model X (m)", ylabel="Model Y (m)")
    xy.set_aspect("equal")
    xy.legend(frameon=False, fontsize=8, loc="center")
    for ax, label in ((speeds, "Speed (km/h)"), (loading, "Front normal load (N)"),
                      (rotation, "Roll and dashed sideslip (rad)")):
        ax.set(xlabel="Reference metres from geometric exit", ylabel=label)
        for marker in (0, 62):
            ax.axvline(marker, color="#888888", ls=":", lw=.75)
        ax.grid(alpha=.20)
    fig.savefig(out / "turn-in-trajectories.png", dpi=150)
    plt.close(fig)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("root", type=Path)
    cli.add_argument("track", type=Path)
    cli.add_argument("--forces-only", action="store_true")
    args = cli.parse_args()
    forces(args.root)
    if not args.forces_only:
        stages(args.root, args.track)
