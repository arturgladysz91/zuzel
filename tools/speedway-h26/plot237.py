"""Render speed continuation, reduced roll, boot load, and equal-workload timing."""
import argparse
import math
from pathlib import Path

import matplotlib.pyplot as plt

from results237 import load


def chart(root, output):
    forks = load(root / "exit/forks.json.gz")
    c0 = load(root / "exit/refine/A-0.json.gz")
    winner = load(root / "settled/settled-27.json.gz")
    fast = load(root / "exit/C/C-30.json.gz")
    archive = load(root / "mechanics/established-powered-slide.json.gz")
    positive = load(root / "mechanics/positive-steer-pair.json.gz")
    boot = load(root / "rotation/established-powered-slide.json.gz")
    boot = next(row["Samples"] for row in boot["Compare"] if row["Row"]["Variant"] == "R2-boot")
    bench = load(root / "cost/same-host.json.gz")["Workloads"][0]
    fig, grid = plt.subplots(3, 2, figsize=(13.2, 10.1), constrained_layout=True)
    colors = ("#1e456c", "#c45a37", "#2c7261", "#8e4470")
    paths = (("Refine-10 at before-exit fork", c0["Profile"], colors[0], "-"),
             ("Settled recourse", winner["Profile"], colors[2], "-"),
             ("110.18 km/h incomplete", fast["Profile"], colors[1], "--"))

    for label, rows, color, ls in paths:
        straight = [p for p in rows if 565 <= p["Station"] <= 673]
        for ax, field in ((grid[0, 0], "Kph"), (grid[0, 1], "SweptOuter")):
            ax.plot([p["Station"] for p in straight], [p[field] for p in straight], label=label,
                    color=color, linestyle=ls, lw=1.65)
            ax.axvline(forks["Second"]["Entry"], color="#777777", linestyle=":", lw=.7)
    grid[0, 0].set(title="Speed on the following straight and bend", xlabel="Track station (m)", ylabel="km/h")
    grid[0, 1].set(title="Swept outer footprint clearance", xlabel="Track station (m)", ylabel="Metres")
    a5 = load(root / "exit/refine/A-5.json.gz")["Profile"]
    near = [p for p in a5 if 582 <= p["Station"] <= 603]
    grid[0, 1].plot([x["Station"] for x in near], [x["SweptOuter"] for x in near], lw=1.2, ls=":",
                    color=colors[3], label="98.39 km/h late-fork carrier")
    grid[0, 1].axhline(.5, color="#555555", linestyle=":", lw=.8)

    def series(panel, check, rows, label, color, field, convert=lambda x: x, width=1.55):
        start = check["Tape"]["Seed"]["State"]["Time"]
        panel.plot([s["Time"] - start for s in rows], [convert(s[field]) for s in rows],
                   label=label, color=color, lw=width)

    deg = math.degrees
    p = grid[1, 0]
    series(p, positive, positive["C"]["Profile"], "Exact C", colors[0], "Roll", deg)
    for name, color in (("R0", colors[1]), ("R1", colors[3]), ("R2", colors[2])):
        v = next(v for v in positive["Variants"] if v["Name"] == name)
        series(p, positive, v["Receipts"][1]["Profile"], name, color, "Roll", deg, 1.15 if name == "R1" else 1.55)
    p.axvline(.05, color="#777777", ls=":", lw=.8)
    p.set(title="Matched steering perturbation at 109.97 km/h", xlabel="Elapsed time (s)", ylabel="Roll (°)")

    p = grid[1, 1]
    series(p, archive, archive["C"]["Profile"], "Exact C", colors[0], "Roll", deg)
    for name, color in (("R0", colors[1]), ("R2", colors[3])):
        v = next(v for v in archive["Variants"] if v["Name"] == name)
        series(p, archive, v["Receipts"][1]["Profile"], name, color, "Roll", deg)
    series(p, archive, boot, "R2 + boot", colors[2], "Roll", deg)
    p.set(title="Established powered slide", xlabel="Elapsed time (s)", ylabel="Roll (°)")

    p = grid[2, 0]
    series(p, archive, archive["C"]["Profile"], "Exact C", colors[0], "BootNormal")
    series(p, archive, boot, "R2 + boot", colors[2], "BootNormal")
    p.set(title="Unilateral boot support during the slide", xlabel="Elapsed time (s)", ylabel="Normal force (N)")

    p = grid[2, 1]
    c_cpu = sum(s["TotalCpu"] for s in bench["C"])
    names = ("R2-boot", "R2", "R0")
    times = [sum(a["Cost"]["TotalCpu"] for a in b["Repetitions"]) for name in names
             for b in bench["R"] if b["Name"] == name and b["Mesh"] == .010] + [c_cpu]
    labels = ["R2 + boot", "R2", "R0", "Exact C"]
    p.barh(labels, times, color=[colors[2], colors[3], colors[1], colors[0]], height=.53)
    for i, t in enumerate(times):
        p.text(t + .06, i, f"{t:.2f} s", va="center")
    p.set(title="Equal 14.4 s accepted coast workload", xlabel="Total thread CPU (s)", xlim=(0, c_cpu * 1.18))

    for ax in grid.flat:
        ax.spines[["top", "right"]].set_visible(False)
        ax.grid(axis="x" if ax == grid[2, 1] else "y", alpha=.17)
        ax.set_axisbelow(True)
        if ax != grid[2, 1]:
            ax.legend(frameon=False, loc="best", fontsize=8)
    fig.suptitle("Study 237 | Exit continuation and reduced roll dynamics", fontsize=17, fontweight="bold")
    fig.savefig(output, dpi=150, facecolor="white")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    chart(args.root, args.output)
