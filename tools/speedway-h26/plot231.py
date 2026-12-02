"""Draw measured alignment and longer-horizon witnesses for Study #231."""

import argparse
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt

from verify229 import load


def plot(root, output):
    d = root.parent
    ctrl = load(d / "speedway230/screen/recovery-21.json.gz")
    previous_fast = load(d / "speedway229/limit/limit-17-855.json.gz")
    candidates = [(folder, row) for folder in ("corridor", "plateau", "held")
                  for row in load(root / folder / "results.json")]
    long = [(folder, row) for folder in ("hybrid", "speed") for row in load(root / folder / "results.json")]
    folder, best = max(candidates, key=lambda x: (x[1]["Corridors"][0]["AccelerationMeters"], x[1]["First"]["End"]))
    def rank(row):
        return (sum(a["Completed"] for a in row["Arcs"]),
                sum(a["Completed"] and a["PeakKph"] > 100 for a in row["Arcs"]), row["Arcs"][-1]["End"])
    long_folder, continuation = max(long, key=lambda x: rank(x[1]))
    cases = [("Recovery-21", "#252932", "recovery-21", ctrl),
             ("#229 two-straight reference", "#1c63a0", "limit-17-855", previous_fast),
             ("Longest new acceleration corridor", "#107453", best["Id"], load(root / folder / (best["Id"] + ".json.gz"))),
             ("Longest new continuation", "#a84f0a", continuation["Id"], load(root / long_folder / (continuation["Id"] + ".json.gz")))]
    reference = ctrl["First"]["Exit"]
    fig, axes = plt.subplots(2, 3, figsize=(15, 8.6), layout="constrained")
    xy, speed, drive, outside, curvature, roll = axes.flat
    for label, colour, ident, case in cases:
        rows = case["Profile"]
        x = [r["Station"] - reference for r in rows]
        xy.plot([r["X"] for r in rows], [r["Y"] for r in rows], color=colour, lw=1.5, label=label)
        for ax, field in ((speed, "Kph"), (drive, "Drive"), (curvature, "Curvature"), (roll, "Roll")):
            factor = 100 if field == "Drive" else 1
            ax.plot(x, [factor * r[field] for r in rows], color=colour, lw=1.3)
        witness = root / "witness" / (ident + ".sweeps.json.gz")
        if witness.is_file():
            for straight in load(witness)["Straights"]:
                intervals = straight["Intervals"][::10]
                outside.plot([r["Station"] - reference for r in intervals], [r["SweptOuter"] for r in intervals], color=colour, lw=1.4)
    xy.set(title="Actual XY trajectories", xlabel="X (m)", ylabel="Y (m)", aspect="equal")
    xy.legend(frameon=False, loc="center", fontsize=8)
    speed.set(title="Accepted speed", ylabel="Speed (km/h)")
    speed.axhline(100, color="#7b838d", lw=.9, ls="--")
    drive.set(title="Active Drive", ylabel="Drive (%)")
    outside.set(title="Complete swept footprint to outer edge", ylabel="Conservative clearance (m)")
    outside.axhline(.5, color="#9f3331", lw=.9, ls="--")
    curvature.set(title="Velocity-path curvature", ylabel="Signed curvature (m⁻¹)")
    roll.set(title="Actual roll", ylabel="Roll (rad)")
    for ax in (speed, drive, outside, curvature, roll):
        ax.set_xlabel("Station after first exit (m)")
    for ax in axes.flat:
        ax.spines[["right", "top"]].set_visible(False)
        ax.grid(alpha=.21)
    fig.suptitle("Study #231  |  Early outside alignment and continuous cornering", fontsize=16, fontweight="bold")
    fig.savefig(output, dpi=160)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plot(args.root, args.output)
