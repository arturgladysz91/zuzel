"""Render the matched mechanical responses and D-54 boundary diagnosis."""
import argparse
import math
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
from matplotlib import pyplot as plt

from results237 import load


def main(root):
    fig, grid = plt.subplots(2, 2, figsize=(11, 7.5), layout="constrained")
    fig.suptitle("H57-G | Matched roll response and D-54 lateral recovery", fontsize=14)
    palette = {"Exact C": "#182d45", "R2 + boot": "#157a6e", "Pitch + heave + boot": "#ce681b"}
    for ax, name, title in zip(grid[0], ("positive-steer-pair", "established-powered-slide"),
                               ("Positive steering pulse", "Established powered slide"), strict=True):
        data = load(root / "mechanics" / (name + ".json.gz"))
        begin = data["Tape"]["Seed"]["State"]["Time"]
        def draw(rows, label):
            ax.plot([row["Time"] - begin for row in rows], [math.degrees(row["Roll"]) for row in rows],
                    label=label, color=palette[label], lw=1.6)
        draw(data["C"]["profile"], "Exact C")
        for model, label in (("R2-boot", "R2 + boot"), ("pitch-heave", "Pitch + heave + boot")):
            record = next(row for row in data["Results"] if row["Row"]["Variant"] == model and row["Row"]["Mesh"] == .010)
            draw(record["Profile"], label)
        ax.axvline(.05, color="#7c8288", ls="--", lw=.9, label="Earliest activation")
        ax.set(title=title, xlabel="Time since request (s)", ylabel="Roll (degrees)")
        ax.legend(fontsize=8, loc="best")
    race = load(root / "recourse/archived-viability.json.gz")
    for i, series in enumerate(race["Baselines"]):
        rows = [r for r in series["Review"] if r["Seed"]["Distance"] <= 670]
        x = [r["Seed"]["Distance"] for r in rows]
        for ax, observation in zip(grid[1], ("Outward", "Surplus"), strict=True):
            ax.plot(x, [r["Risk"][observation] for r in rows], label=series["Id"], lw=1.6, color=list(palette.values())[i])
    for ax, title, y in zip(grid[1], ("D-54 leaves the turn outward", "Predicted lateral stopping margin"),
                           ("Outward velocity (m/s)", "Diagnostic surplus (m)"), strict=True):
        ax.axvline(race["Bend"]["Entry"], color="#7c8288", ls="--", lw=.9, label="Geometric entry")
        ax.axhline(0, color="#7c8288", lw=.6)
        ax.set(title=title, xlabel="Reference station (m)", ylabel=y)
        ax.legend(fontsize=8, loc="best")
    for ax in grid.flat:
        ax.grid(alpha=.21)
    fig.savefig(root / "response.png", dpi=145)
    plt.close(fig)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    main(parser.parse_args().root)
