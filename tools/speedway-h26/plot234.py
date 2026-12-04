"""Draw the matched high-speed approach profiles from measured states."""
import argparse
import gzip
import json
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt


def read(path):
    with gzip.open(path, "rt", encoding="utf-8-sig") as file:
        return json.load(file)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    causes = args.archive / "causes"
    with (causes / "causes.json").open(encoding="utf-8-sig") as stream:
        index = json.load(stream)
    entry = index["Window"]["Entry"]
    with (causes / "prefix-divergence.json").open(encoding="utf-8-sig") as stream:
        first_divergence = json.load(stream)[0]["NearestReviewStation"]
    paths = [("B-100-0 · full recovery", "#183c59", read(causes / "witness.json.gz")["Profile"])]
    colors = ("#469ec4", "#c7812a", "#9d527f", "#b7393c")
    for record, color in zip(index["Cases"], colors, strict=True):
        trace = read(causes / (record["id"] + ".json.gz"))
        paths.append((f'{record["TargetKph"]} km/h approach', color, [pair["Test"] for pair in trace["Paired"]]))
    fig, grid = plt.subplots(2, 2, sharex=True, figsize=(12.5, 6.7), layout="constrained")
    fields = (("Kph", "Speed (km/h)"), ("FrontNormal", "Front normal load (N)"),
              ("EffectiveRollMomentum", "Roll-axis angular momentum (kg·m²/s)"),
              ("VelocityError", "Velocity direction relative to road (rad)"))
    for ax, (field, label) in zip(grid.flat, fields, strict=True):
        for name, color, rows in paths:
            curve = [p for p in rows if -60 <= p["Station"] - entry <= 35]
            ax.plot([p["Station"] - entry for p in curve], [p[field] for p in curve],
                    lw=2.4 if name.startswith("B-") else 1.55, color=color, label=name)
            if not name.startswith("B-"):
                end = curve[-1]
                ax.scatter(end["Station"] - entry, end[field], color=color, s=22, zorder=10)
        ax.axvline(0, color="#263a42", lw=1, ls="--", alpha=.55)
        ax.axvline(first_divergence - entry, color="#777777", lw=1, ls=":", alpha=.7)
        ax.set_title(label, fontsize=11, loc="left")
        ax.set_xlim(-60, 35)
        ax.grid(axis="y", alpha=.20)
        ax.spines[["top", "right"]].set_visible(False)
    for ax in grid[1]:
        ax.set_xlabel("Track station relative to bend entry (m)")
    fig.suptitle("High-speed preparation begins before the roll refusal", fontsize=17, x=.03, ha="left")
    handles, labels = grid[0, 0].get_legend_handles_labels()
    fig.legend(handles, labels, loc="outside lower center", ncol=5, frameon=False, fontsize=9)
    fig.savefig(args.output, dpi=160)


if __name__ == "__main__":
    main()
