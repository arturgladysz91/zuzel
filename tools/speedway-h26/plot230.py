"""Plot actual Study #230 motion, outer margin, speed, and turning curvature."""

import argparse
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt

from verify229 import load
from verify230 import merit


def plot(root, output):
    baseline = load(root / "screen/recovery-21.json.gz")
    rows = [(stage, r) for stage in ("screen", "refine", "anchor", "focus", "isolate")
            for r in load(root / stage / "screen.json") if r["Plan"]]
    w = baseline["First"]
    styles = {"A-early": "#1666a0", "B-progressive": "#008374", "C-radius": "#995000",
              "D-inward-apex": "#834093", "E-free-line": "#ad3847"}
    fig, axs = plt.subplots(2, 2, figsize=(12, 8), layout="constrained")
    for family, colour in {"Recovery-21": "#22242b", **styles}.items():
        label = family
        if family == "Recovery-21":
            path = baseline
        else:
            candidates = [pair for pair in rows if pair[1]["Plan"]["Technique"] == family]
            if family == "C-radius":
                # Show the high-entry trajectory used for the matched first-20-m comparison.
                stage, row = next(pair for pair in candidates if pair[1]["Id"] == "settled-C-radius-75-2")
            else:
                stage, row = min(candidates, key=lambda x: merit(x[1]))
            path = load(root / stage / (row["Id"] + ".json.gz"))
            if not row["Metrics"]["Completed"]:
                label += " (incomplete)"
        profile = path["Profile"]
        s = [p["Station"] - w["Exit"] for p in profile]
        short = [(x, p) for x, p in zip(s, profile) if 0 <= x <= w["Entry"] - w["Exit"]]
        bend = [(x, p) for x, p in zip(s, profile) if w["Entry"] <= p["Station"] <= w["NextExit"]]
        axs[0, 0].plot([p["X"] for p in profile], [p["Y"] for p in profile], color=colour, lw=1.5, label=label)
        axs[0, 1].plot(s, [p["Kph"] for p in profile], color=colour, lw=1.5)
        axs[1, 0].plot([x for x, _ in short], [p["CentreOuterMeters"] for _, p in short], color=colour, lw=1.5)
        axs[1, 1].plot([x for x, _ in bend], [p["Curvature"] for _, p in bend], color=colour, lw=1.5)
    axs[0, 0].set(title="Actual XY trajectory", xlabel="X (m)", ylabel="Y (m)", aspect="equal")
    axs[0, 0].legend(frameon=False, loc="lower right", fontsize=8)
    axs[0, 1].set(title="Speed profile", xlabel="Station after previous exit (m)", ylabel="Speed (km/h)")
    axs[0, 1].axhline(100, color="#7b838d", lw=.9, ls="--")
    axs[1, 0].set(title="Outside position on the straight", xlabel="Station after previous exit (m)", ylabel="Centre to outer boundary (m)")
    for folder, case, label, colour in (
            ("screen", "D-inward-apex-75-2", "Outward overshoot", "#51545b"),
            ("focus", "focused-925-0", "Widest settled run", "#849030")):
        extra = load(root / folder / (case + ".json.gz"))["Profile"]
        samples = [p for p in extra if w["Exit"] <= p["Station"] <= w["Entry"]]
        axs[1, 0].plot([p["Station"] - w["Exit"] for p in samples], [p["CentreOuterMeters"] for p in samples],
                      ls="--", color=colour, lw=1.2, label=label)
    axs[1, 0].legend(frameon=False, loc="lower right", fontsize=8)
    axs[1, 1].set(title="Bend curvature from the velocity vector", xlabel="Station after previous exit (m)", ylabel="Signed curvature (m⁻¹)")
    for ax in axs.flat:
        ax.spines[["right", "top"]].set_visible(False)
        ax.grid(alpha=.22)
    for mark in (0, w["Entry"] - w["Exit"], w["NextExit"] - w["Exit"]):
        axs[0, 1].axvline(mark, color="#a6acb4", lw=.7, ls=":")
    fig.suptitle("Study #230  |  Outside line and larger-radius entry", fontsize=16, fontweight="bold")
    fig.savefig(output, dpi=170)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plot(args.root, args.output)
