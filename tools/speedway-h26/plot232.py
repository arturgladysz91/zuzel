"""Plot Study #232 measured pulse outcomes, losses and reached racing speeds."""
import argparse
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.lines import Line2D
import numpy as np

from results232 import load


def render(root):
    rows = load(root / "mechanics.json")
    colors = dict(zip("ABCDE", plt.get_cmap("tab10").colors))
    fig, grid = plt.subplots(2, 2, figsize=(12, 8), layout="constrained")
    straight, slide, energy, racing = grid.flat
    for model in colors:
        cases = [r for r in rows if r["Model"] == model and r["ActiveSeconds"] >= .15]
        coast = [r for r in cases if r["Input"] == "closed" and r["Scenario"].startswith("straight-")]
        slide_case = [r for r in cases if r["Scenario"] == "slide" and r["Input"] in {"closed", "part", "high", "full"}]
        style = ":" if model == "D" else "-"
        straight.plot([r["StartKph"] for r in coast], [r["Along"] for r in coast], marker="o",
                      ls=style, label=model, color=colors[model])
        slide.plot([100 * r["Drive"] for r in slide_case], [r["Along"] for r in slide_case],
                   marker="o", ls=style, color=colors[model])
        case = next(r for r in slide_case if r["Input"] == "high")
        n = len(energy.containers) // 3
        layers = {"Shear": case["ShearLossJ"], "Soil displacement": case["SoilLossJ"], "Engine drag": case["EngineLossJ"]}
        bottom = 0
        for (label, height), fill in zip(layers.items(), ("#6080a1", "#ba7448", "#a9a9a9"), strict=True):
            energy.bar(n, height, bottom=bottom, color=fill, label=label if n == 0 else None)
            bottom += height
        path = root / f"speed-{model}.json"
        if path.exists():
            cases = [r["Metrics"] for r in load(path) if r["Metrics"]["PeakKph"] is not None]
            for done in (False, True):
                subset = [r for r in cases if r["Completed"] == done]
                racing.scatter([r["PeakKph"] for r in subset], [r["End"] for r in subset], alpha=.7,
                               color=colors[model], marker="o" if done else "x", s=30)
    straight.set(title="Straight, closed Drive", xlabel="Physically reached speed (km/h)", ylabel="Tangential acceleration (m/s²)")
    slide.set(title="Established slide, matched steering", xlabel="Requested Drive (%)", ylabel="Tangential acceleration (m/s²)")
    energy.set(title="Loss during 75% Drive on the established slide", ylabel="Integrated work (J)",
               xticks=np.arange(5), xticklabels=list(colors))
    racing.set(title="Reached-state continuation", xlabel="Measured ordinary peak (km/h)",
               ylabel="Last accepted track station (m)")
    for axis in (straight, slide):
        axis.axhline(0, color="grey", lw=.8)
    for axis in (straight, slide, energy, racing):
        axis.grid(axis="y", alpha=.22)
    straight.legend(title="Variant", frameon=False, ncol=5)
    energy.legend(frameon=False)
    racing.legend(handles=[Line2D([], [], marker="o", linestyle="None", color="#595959", label="Bend +22 m"),
                           Line2D([], [], marker="x", linestyle="None", color="#595959", label="Stopped")],
                  frameon=False)
    fig.savefig(root / "mechanics-and-racing.png", dpi=150)
    plt.close(fig)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("root", type=Path)
    render(cli.parse_args().root)
