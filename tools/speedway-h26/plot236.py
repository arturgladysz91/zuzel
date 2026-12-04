"""Render actual model trajectories, force bounds and matched diagnostics."""
import argparse
from pathlib import Path

import matplotlib.pyplot as plt

from results236 import load


def plot(root, output):
    a = load(root / "analysis.json")
    e = load(root / "envelope/envelope.json.gz")
    live = load(root / "runtime/matched-live.json.gz")
    fastest = a["ExactSearch"]["prior-exit"]["Fastest"]
    b = load(root / "exact/prior-exit" / (fastest + ".json.gz"))
    r_direct = load(root / "reduced/direct.json")
    r_id = max(r_direct["Results"], key=lambda x: x["Score"]["ReachedStation"])["Name"]
    r_archive = root / "reduced" / (r_id + ".json.gz")
    d = load(r_archive) if r_archive.exists() else None
    reference = live["A"]["Profile"]
    palette = ("#173f69", "#bd561e", "#326e5f", "#9d3e64")
    fig, grid = plt.subplots(3, 2, figsize=(13.2, 10.1), constrained_layout=True)

    ax = grid[0, 0]
    for label, p, color, style in (
        ("Exact C · refine-10", reference, palette[0], "-"),
        ("Exact C · direct", b["Profile"], palette[1], "--"),
        ("R · feedback", live["C"]["Profile"], palette[2], "-"),
        ("R · direct", d["Profile"] if d else [], palette[3], ":"),
    ):
        ax.plot([x["X"] for x in p], [x["Y"] for x in p], color=color, linestyle=style, lw=1.75, label=label)
        if p:
            ax.scatter(p[-1]["X"], p[-1]["Y"], s=18, color=color)
    ax.set(title="Actual XY trajectories from the matched root", xlabel="X (m)", ylabel="Y (m)")
    ax.set_aspect("equal", adjustable="datalim")
    ax.legend(frameon=False, loc="best", fontsize=8)

    ax = grid[0, 1]
    line = next(x for x in e["Lines"] if x["Id"] == a["Envelope"]["optimistic"]["Fastest"])
    for item, color in zip(line["Bounds"], palette):
        name = item["Assumptions"].replace("-", " ")
        ax.plot(line["Station"], item["SpeedKph"], lw=1.45, label=name.capitalize(), color=color)
    ax.plot([x["Station"] for x in reference], [x["Kph"] for x in reference], color="#292929", lw=1.05,
            linestyle="--", label="Exact C · refine-10")
    ax.axvline(e["Window"]["Entry"], color="#777777", linestyle=":", lw=1)
    ax.set(title="Force-envelope speeds on one legal geometric line", xlabel="Station (m)", ylabel="km/h")
    ax.legend(frameon=False, loc="best", fontsize=8)

    ax = grid[1, 0]
    geometry = load(root / "references/geometry-audit.json.gz")
    cells = next(x["Samples"] for x in geometry["Samples"] if x["Id"] == "continuation-00")
    cells = [x for x in cells if 420 < x["Station"] < 474]
    x = [r["Station"] for r in cells]
    ax.plot(x, [100 * r["Legacy235"] for r in cells], ls="--", color=palette[1], label="Study 235 convention")
    ax.plot(x, [100 * r["Measurement"]["Fraction"] for r in cells], color=palette[0], label="Physical width from inner kerb")
    ax.set(title="Corrected width on the historical straight", xlabel="Station (m)", ylabel="Position (% of physical width)")
    ax.legend(frameon=False, fontsize=8)

    ax = grid[1, 1]
    pair = load(root / "reduced/matched-mechanics.json.gz")["Validation"]
    p = next(x for x in pair if x["Name"] == "standing-full-launch")
    c = p["C"]["Profile"]
    rr = p["R"][1]["Profile"]
    ax.plot([s["Time"] for s in c], [s["Kph"] for s in c], color=palette[0], label="Exact C · 2.5 ms")
    ax.plot([s["Time"] for s in rr], [s["Kph"] for s in rr], color=palette[2], ls="--", label="R · 10 ms")
    ax.axvline(.05, color="#777777", linestyle=":", lw=1)
    ax.set(title="Matched standing launch", xlabel="Elapsed time (s)", ylabel="km/h")
    ax.legend(frameon=False, fontsize=8)

    ax = grid[2, 0]
    p = next(x for x in pair if x["Name"] == "positive-steer-pair")
    t0 = p["Seed"]["State"]["Time"]
    for fields, label, color in ((p["C"]["Profile"], "Exact C", palette[0]), (p["R"][1]["Profile"], "R", palette[2])):
        ax.plot([row["Time"] - t0 for row in fields],
                [row["Roll"] * 180 / 3.141592653589793 for row in fields], color=color, label=label)
    ax.axvline(.05, color="#777777", linestyle=":", lw=1)
    ax.set(title="Same 109.97 km/h root and steer request", xlabel="Elapsed time (s)", ylabel="Roll (degrees)")
    ax.legend(frameon=False, fontsize=8)

    ax = grid[2, 1]
    timing = a["SameHostCost"]
    y = [timing["C"]["TotalCpu"], timing["R"]["TotalCpu"]]
    ax.barh(["R · 10 ms", "Exact C · 2.5 ms"], y[::-1], color=[palette[2], palette[0]], height=.48)
    ax.set(xlabel="Total thread CPU (s)", title="Equal 14.4 s accepted coast workload", xlim=(0, max(y) * 1.22))
    for i, t in enumerate(y[::-1]):
        ax.text(t + .06, i, f"{t:.2f} s", va="center")
    for ax in grid.flat:
        ax.spines[["top", "right"]].set_visible(False)
        ax.grid(axis="x" if ax == grid[2, 1] else "y", alpha=.18)
        ax.set_axisbelow(True)
    fig.suptitle("Study 236 | Exact C and reduced-order R", fontsize=18, fontweight="bold")
    fig.savefig(output, dpi=150, facecolor="white")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plot(args.root, args.output)
