"""Plot the measured options and recorded races for Study 240."""
import argparse
import gzip
import json
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt


def data(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8") as file:
            return json.load(file)
    return json.loads(path.read_text(encoding="utf-8"))


def draw(root, output):
    colors = ["#1b7d83", "#d27b54", "#736188", "#8ba069"]
    fig, panels = plt.subplots(2, 3, figsize=(15.4, 8.6), layout="constrained")
    fig.suptitle("Study 240  |  Adaptive authority and race pace", fontsize=20, fontweight="bold")
    ax = panels[0, 0]
    for i, cap in enumerate(("6.5", "10", "12")):
        d = data(root / "interventions" / f"band-70-1-fixed-{cap}.json.gz")
        w = d["Bends"][0]["Window"]
        series = [x for x in d["Decisions"] if w["Entry"] - 8 <= x["Station"] <= w["Finish"]]
        ss = [x["Station"] - w["Entry"] for x in series]
        ax.plot(ss, [x["ActualAy"] for x in series], color=colors[i], label=f"Actual, cap {cap}")
        ax.plot(ss, [x["DesiredAy"] for x in series], color=colors[i], alpha=.52, ls="--", lw=.9)
    ax.set(xlabel="Station from entry (m)", ylabel="Lateral acceleration (m/s²)",
           title="Matched 70 km/h authority test")
    ax.legend(fontsize=8, loc="best")

    ax = panels[0, 1]
    d = data(root / "frontier" / "frontier-75-37.json.gz")
    w = d["Bends"][0]["Window"]
    ss = [x["Station"] - w["Entry"] for x in d["Motion"]]
    ax.axvspan(0, w["NextExit"] - w["Entry"], color="#dce8e7")
    ax.plot(ss, [x["Kph"] for x in d["Motion"]], color=colors[0], lw=1.6)
    ax.set(xlabel="Station from entry (m)", ylabel="Speed (km/h)", title="75 km/h band and exit recovery")
    ax2 = ax.twinx()
    ax2.plot(ss, [x["Roll"] * 57.29578 for x in d["Motion"]], color=colors[1], lw=1.15)
    ax2.set(ylabel="Roll (°)")

    ax = panels[0, 2]
    selected = data(root / "race" / "winner-0.010.json.gz")
    base = data(root / "race" / "base-0.010.json.gz")
    for d, color, label in ((selected, colors[0], "Adaptive"), (base, colors[1], "Study 239")):
        ss = [r["Station"] - d["Root"]["Station"] for r in d["Motion"]]
        ax.plot(ss, [r["Kph"] for r in d["Motion"]], color=color, lw=1.3, label=label)
    ax.set(xlabel="Track station from start (m)", ylabel="Speed (km/h)", title="Four circuits plus final recovery")
    ax.legend(fontsize=8)

    ax = panels[1, 0]
    for d, color, label in ((base, colors[1], "Study 239"), (selected, colors[0], "Adaptive")):
        rows = d["Motion"]
        ax.plot([x["X"] for x in rows], [x["Y"] for x in rows], color=color, lw=1.15, label=label)
    ax.set_aspect("equal", adjustable="datalim")
    ax.set(xlabel="X (m)", ylabel="Y (m)", title="Continuous full-race trajectories")
    ax.legend(fontsize=8, loc="center")

    ax = panels[1, 1]
    sizes = [5, 10, 20]
    d = data(root / "race" / "races.json")["Benchmarks"]
    candidate = [r for r in d if r["Name"] == "winner"]
    for i, key in enumerate(("P50", "P95", "P99", "Maximum")):
        ax.plot(sizes, [r["Cost"]["Live240"][key] for r in candidate], marker="o",
                color=colors[i], lw=1.5, label=key)
    ax.axhline(50, color="#263842", ls=":", lw=1.15, label="FAST50")
    ax.set(yscale="log", xticks=sizes, xlabel="Nominal integration (ms)", ylabel="Decision wall time (ms)",
           title="Live controller deadline margin")
    ax.legend(fontsize=8, loc="best")

    ax = panels[1, 2]
    w = data(root / "wheelie" / "wheelie-0.010.json.gz")
    ax.plot([x["Time"] for x in w["Exact"]], [1000 * x["FrontGap"] for x in w["Exact"]], ls=":", lw=1.5,
            color="#2a3d44", label="Exact C full launch")
    for id_, color, label in (("strict-full", colors[1], "Reduced full Drive"),
                              ("recover-0.42-0.64", colors[0], "Delayed roll-off and forward posture")):
        track = next(x for x in w["Cases"] if x["Id"] == id_)["Evidence"]
        ax.plot([x["Time"] for x in track], [1000 * x["FrontGap"] for x in track], color=color, lw=1.5, label=label)
    ax.axhline(0, color="#667780", lw=.7)
    ax.set(xlabel="Time after launch (s)", ylabel="Front tyre gap (mm)", title="Front lift and landing")
    ax.legend(fontsize=8, loc="upper right")

    for ax in panels.flat:
        ax.spines[["top", "right"]].set_visible(False)
        ax.grid(alpha=.21)
        ax.set_axisbelow(True)
    fig.savefig(output, dpi=145, facecolor="white")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("root", type=Path)
    cli.add_argument("output", type=Path)
    args = cli.parse_args()
    draw(args.root, args.output)
