"""Plot the sealed Study 239 mechanical and sporting comparisons."""
import argparse
import gzip
import json
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.colors import ListedColormap


def read(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8") as handle:
            return json.load(handle)
    return json.loads(path.read_text(encoding="utf-8"))


def plot(root, output):
    fig, axes = plt.subplots(2, 3, figsize=(15.4, 9.2), layout="constrained")
    fig.suptitle("Study 239  |  Cornering balance, throttle and replay", fontsize=20, fontweight="bold")
    colors = ["#258188", "#d27952", "#695888", "#7b9b66"]
    ax = axes[0, 0]
    for i, identifier in enumerate(["R2-boot", "pitch-heave"]):
        audit = read(root / "audit" / f"audit-{identifier}.json.gz")
        data = [x for g in audit["Dataset"] for x in g["Rows"]]
        rejected = [x for x in data if x["Stop"] == "R swept hard-part ground"]
        later = sum(x["Corrected"]["Stop"] == "R swept hard-part ground" for x in rejected)
        ax.bar(i - .17, len(rejected), .30, color=colors[1], label="Original refusal" if i == 0 else None)
        ax.bar(i + .17, later, .30, color=colors[0], label="Later peg limit" if i == 0 else None)
        ax.bar_label(ax.containers[-2], padding=3)
        ax.bar_label(ax.containers[-1], padding=3)
    ax.set(xticks=[0, 1], xticklabels=["R2 + boot", "Pitch/heave"], ylabel="Histories", title="Original and later hard-part refusals")
    ax.set_ylim(0, 350)
    ax.legend(loc="upper right", fontsize=8)

    ax = axes[0, 1]
    result = read(root / "equilibria" / "trim-coupled-three-axis.json.gz")
    speeds = sorted({x["Kph"] for x in result})
    radii = sorted({x["Radius"] for x in result})
    cases = {(x["Radius"], x["Kph"]): x for x in result}
    flag = lambda x: int(x["Sustainable"]) + 2 * int(x["Feedback"]["Sustainable"])
    cells = [[flag(cases[r, v]) for v in speeds] for r in radii]
    ax.imshow(cells, aspect="auto", interpolation="nearest",
              cmap=ListedColormap(["#e9edf0", "#70698b", "#5a9a9c", "#1a5d62"]), vmin=0, vmax=3)
    ax.set(xticks=range(len(speeds)), xticklabels=speeds, yticks=range(len(radii)),
           yticklabels=[f"{r:g}" for r in radii], xlabel="Speed (km/h)", ylabel="Radius (m)",
           title="Three-axis local equilibria")
    for row, values in enumerate(cells):
        for col, code in enumerate(values):
            ax.text(col, row, ["—", "O", "F", "O+F"][code], va="center", ha="center",
                    color="white" if code else "#46555f", fontsize=9)
    ax.text(.5, -.18, "O  Open loop    F  Delayed feedback", transform=ax.transAxes, ha="center", fontsize=9)

    ax = axes[0, 2]
    case = read(root / "handling" / "handling-positive-steer-pair.json.gz")
    exact = case["ExactTrace"]
    seed_time = case["Source"]["Seed"]["State"]["Time"]
    ax.plot([x["Time"] - seed_time for x in exact], [x["Roll"] * 57.295779513 for x in exact],
            lw=1.5, color="#263940", ls=":", label="Exact C")
    for i, identifier in enumerate(["R2-boot", "pitch-heave", "coupled-three-axis", "rider-pads"]):
        row = next(x for x in case["Variants"] if x["Mesh"] == .01 and x["Id"] == identifier)
        samples = row["Motion"]
        ax.plot([x["Time"] - row["Initial"]["Time"] for x in samples],
                [x["Roll"] * 57.295779513 for x in samples], lw=1.6, color=colors[i], label=identifier)
    ax.axvline(.05, color="#263940", lw=.9, ls="--", label="First activation")
    ax.set(xlabel="Time after request (s)", ylabel="Roll (°)", title="Matched positive steering response")
    ax.legend(fontsize=8, loc="best")

    run = read(root / "bend" / "standing-coupled-three-axis-T12.json.gz")
    rows = run["Motion"]
    sta = [x["Station"] - rows[0]["Station"] for x in rows]
    metrics = read(root / "bend" / "bend-standing-coupled-three-axis.json")["Window"]
    entry, leave = (metrics[k] - rows[0]["Station"] for k in ("Entry", "NextExit"))
    ax = axes[1, 0]
    ax.axvspan(entry, leave, color="#e5edf0", zorder=0, label="Geometric bend")
    ax.plot(sta, [x["Kph"] for x in rows], color=colors[0], lw=2, label="Speed")
    other = ax.twinx()
    other.plot(sta, [100 * x["Drive"] for x in rows], color=colors[1], lw=1.2, alpha=.9)
    ax.set(xlabel="Track station from start (m)", ylabel="Speed (km/h)", title="Standing start, bend and +22 m")
    other.set(ylabel="Applied Drive (%)", ylim=(0, 104))
    ax.legend(fontsize=8, loc="lower right")

    ax = axes[1, 1]
    profile = read(root / "progress" / "progress-standing-coupled-three-axis-0.010.json.gz")
    points = profile["Motion"]
    ends = [0] + profile["LapTimes"]
    for i, (start, end) in enumerate(zip(ends, ends[1:])):
        choose = [r for r in points if start <= r["Time"] <= end]
        ax.plot([r["X"] for r in choose], [r["Y"] for r in choose], color=colors[i], lw=1.15,
                alpha=.86, label=f"Circuit {i + 1}")
    ax.set_aspect("equal", adjustable="datalim")
    ax.set(xlabel="X (m)", ylabel="Y (m)", title="Four continuous circuits")
    ax.legend(fontsize=8, loc="center")

    ax = axes[1, 2]
    roots = ["Historical slide", "Slide initiation", "Held curve", "Held boot load"]
    names = ["established-powered-slide", "slide-initiation", "held-curve", "held-boot-load"]
    for i, name in enumerate(names):
        data = read(root / "knots" / f"knots-{name}.json")["Trials"]
        constant = [x for x in data if len({k["Drive"] for k in x["Plan"]["Controls"]}) == 1]
        varying = [x for x in data if len({k["Drive"] for k in x["Plan"]["Controls"]}) > 1]
        ax.barh(i + .17, max(x["PaidSlide"] for x in varying), .29, color=colors[0],
                label="Variable Drive" if i == 0 else None)
        ax.barh(i - .17, max(x["PaidSlide"] for x in constant), .29, color=colors[1],
                label="Fixed Drive" if i == 0 else None)
    ax.set(yticks=range(4), yticklabels=roots, xlabel="Powered inward slide coverage (s)",
           title="Multi-knot search, matched roots")
    ax.legend(fontsize=8, loc="lower right")

    for ax in axes.flat:
        ax.spines[["top", "right"]].set_visible(False)
        ax.set_axisbelow(True)
        if ax is not axes[0, 1]:
            ax.grid(alpha=.22)
    fig.savefig(output, dpi=145, facecolor="white")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("data", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plot(args.data, args.output)
