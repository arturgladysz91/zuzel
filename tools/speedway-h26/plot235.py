"""Render actual Study 235 trajectory, force and matched-factor profiles."""
import argparse
from pathlib import Path

import matplotlib.pyplot as plt
from results235 import read


def plot(root, output):
    causal = root / "causal"
    fork = read(causal / "fork.json")
    data = read(root / "analysis.json")
    fig, grid = plt.subplots(3, 2, figsize=(13.2, 10.1), constrained_layout=True)
    colors = ("#163b67", "#c54527", "#9a6915", "#235d4f")
    cases = (
        ("B-100-0, complete", causal / "controls/B-100-0.json.gz"),
        ("#234 115 km/h witness", causal / "controls/recourse-04.json.gz"),
        ("Fork-47, 117.97 km/h", root / "recourse/fork-47.json.gz"),
    )
    best = data["Sporting"]["continuation"]["Fastest"]
    if best:
        cases += (("Fastest new early-root completion", root / "sport/continuation" / (best["Id"] + ".json.gz")),)
    for (label, file), color in zip(cases, colors):
        profile = read(file)["Profile"]
        approach = [s for s in profile if 417 <= s["Station"] <= 515]
        xy = [s for s in profile if 417 <= s["Station"] <= 600]
        grid[0, 0].plot([s["X"] for s in xy], [s["Y"] for s in xy], color=color, lw=1.6, label=label)
        for ax, key in ((grid[0, 1], "Kph"), (grid[1, 0], "FrontNormal"), (grid[1, 1], "Drive"),
                        (grid[2, 0], "Curvature")):
            ax.plot([s["Station"] for s in approach], [s[key] for s in approach], color=color, lw=1.5)
    grid[0, 0].set(xlabel="X (m)", ylabel="Y (m)", title="Actual XY trajectories")
    grid[0, 0].set_aspect("equal", adjustable="datalim")
    grid[0, 0].legend(frameon=False, loc="best", fontsize=8)
    for ax, (title, units) in zip((grid[0, 1], grid[1, 0], grid[1, 1], grid[2, 0]), (
        ("Speed", "km/h"), ("Front normal load", "N"), ("Activated Drive", "request fraction"), ("Velocity-path curvature", "1/m")
    )):
        ax.set(xlabel="Track station (m)", ylabel=units, title=title, xlim=(417, 515))
        ax.axvline(fork["Root"]["Distance"], color="#777777", linestyle="--", lw=.9)
        ax.axvline(fork["Entry"], color="#777777", linestyle=":", lw=.9)
    grid[1, 1].set_yticks([0, .25, .50, .75, 1])
    ax = grid[2, 1]
    effect = data["FactorialEffects"]["0.25"]
    labels = ["Drive", "Steering", "Forward", "Drive x Steering"]
    bars = [effect[label]["MeanLoad"] for label in labels]
    ax.barh(labels[::-1], bars[::-1], color=["#c54527" if v < 0 else "#2b6b57" for v in bars[::-1]])
    ax.axvline(0, color="#555555", lw=.7)
    ax.set(xlabel="High minus low (N)", title="Matched 0.25 s effects on mean front load", xlim=(-525, 72))
    for label, amount in zip(labels, bars):
        ax.annotate(f"{amount:+.1f}", (amount, label), xytext=(5, 0), textcoords="offset points", va="center", fontsize=9)
    for ax in grid.flat:
        ax.spines[["top", "right"]].set_visible(False)
        ax.grid(axis="x" if ax == grid[2, 1] else "y", alpha=.18)
        ax.set_axisbelow(True)
    fig.suptitle("Study 235 | Front-wheel authority under acceleration", fontsize=18, fontweight="semibold")
    fig.savefig(output, dpi=150, facecolor="white")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plot(args.root, args.output)
