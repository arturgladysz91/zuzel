"""Study #227 analysis of accepted-step trajectory and counterfactual receipts."""
import argparse
import gzip
import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import LineCollection
import numpy as np


def load(path):
    if path.suffix == ".gz":
        with gzip.open(path, "rt", encoding="utf-8-sig") as stream:
            return json.load(stream)
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, value):
    path.write_text(json.dumps(value, indent=2, allow_nan=False) + "\n", encoding="utf-8", newline="\n")


def columns(rows):
    return {key: np.asarray([row[key] for row in rows]) for key in rows[0] if isinstance(rows[0][key], (int, float))}


def duration_filter(mask, elapsed, minimum):
    """Return the start of the first contiguous run of adequate duration."""
    changes = np.diff(np.r_[False, mask, False].astype(int))
    for first, last in zip(np.flatnonzero(changes == 1), np.flatnonzero(changes == -1), strict=True):
        if elapsed[first:last].sum() >= minimum:
            return first
    return None


def label_event(station, selected, step, patience=0.20):
    first = duration_filter(selected, step, patience)
    return float(station[first]) if first is not None else None


def metrics(track, data, probes):
    station, dt = data["Station"], data["Duration"]
    prior = np.r_[station[0], station[:-1]]
    along = np.hypot(np.diff(data["X"], prepend=data["X"][0]), np.diff(data["Y"], prepend=data["Y"][0]))
    time = data["Time"]
    offset_rate = (np.interp(time + .06, time, data["Offset"]) -
                   np.interp(time - .06, time, data["Offset"])) / .12
    drv = data["ActiveDrive"]
    settled = ((np.abs(data["Beta"]) < .10) & (np.abs(data["Roll"]) < .20) &
               (np.abs(data["YawRate"]) < .23) & (np.abs(data["Curvature"]) < .011) &
               (data["FrontNormal"] > 200))
    adjusting = ((np.abs(data["RollRate"]) > .25) | (np.abs(data["YawRate"]) > .23) |
                 (np.abs(data["SteerRate"]) > .25))
    sliding = (np.abs(data["Beta"]) >= .045) | (np.abs(data["ContactSlip"]) >= .17)
    lateral = np.abs(offset_rate) > .40
    strong = (drv > .50) & (data["Acceleration"] > 1)
    reviews = track["Decisions"]
    reports = []
    for arc in track["Approaches"]:
        begin, exit_station, next_entry = arc["Entry"], arc["Exit"], arc["NextEntry"]
        region = (station >= exit_station) & (prior <= next_entry)
        span = np.maximum(0, np.minimum(station, next_entry) - np.maximum(prior, exit_station))
        weight = np.divide(span, np.maximum(station - prior, 1.e-10))
        weight = np.where(region, np.clip(weight, 0, 1), 0)
        phase = (station >= arc["Apex"]) & (station <= next_entry)
        straight = region & (station <= next_entry)
        bend = (station >= begin) & (station <= exit_station)

        def distance(flag):
            return float(np.sum(along * weight * flag))

        def totals(flag):
            return {"Meters": distance(flag), "Seconds": float(np.sum(dt * weight * flag))}

        # A speed target drop in an actual review is measured separately from the body preparing the bend.
        scope = [r for r in reviews if exit_station + 8 < r["Station"] < next_entry]
        preparation = next((r["Station"] for i, r in enumerate(scope[:-2])
                            if all(q["AimSpeed"] < track["Route"]["StraightKph"] - 2 for q in scope[i:i+3])), None)
        estimated = label_event(station, straight & (station > exit_station + 22) &
                                (offset_rate < -.40) & (drv < .50), dt)
        prep_start = preparation if preparation is not None else estimated
        lower = next((r["Station"] for a, r in zip(scope, scope[1:]) if a["Drive"] - r["Drive"] > .12), None)
        if lower is None:
            lower = label_event(station, straight & (station > exit_station + 15) & (drv < .35), dt)
        certified = [p for p in probes if p["Bend"] == arc["Bend"] and p["Reached"]]
        acceleration = label_event(station, phase & strong, dt)
        settled_at = label_event(station, phase & settled, dt)
        exit_index = int(np.searchsorted(station, exit_station))
        reports.append({"Bend": arc["Bend"], "Entry": begin, "ExitPhaseStart": arc.get("ExitPhaseStart"),
                        "GeometricExit": exit_station, "NextEntry": next_entry,
                        "ReferenceMeters": next_entry - exit_station, "TravelledMeters": distance(np.ones_like(region)),
                        "AbsoluteLateralTravelMeters": float(np.sum(np.abs(np.diff(data["Offset"], prepend=data["Offset"][0])) * weight)),
                        "ExitKph": float(np.interp(exit_station, station, data["Kph"])),
                        "ExitPlus22Kph": float(np.interp(exit_station+22, station, data["Kph"])),
                        "PeakKph": float(data["Kph"][straight].max()),
                        "BendMinKph": float(data["Kph"][bend].min()),
                        "BendExitRollRad": float(data["Roll"][exit_index]),
                        "SlidingRecoveryMeters": distance(sliding), "LateralChangeMeters": distance(lateral),
                        "RollYawCorrectionMeters": distance(adjusting), "StableMeters": distance(settled),
                        "StrongAccelerationMeters": distance(strong), "StrongWhileUnsettledMeters": distance(strong & ~settled),
                        "SettledWithoutStrongAccelerationMeters": distance(settled & ~strong),
                        "SettledBeforePreparationWithoutStrongAccelerationMeters":
                            distance(settled & ~strong & (station < prep_start)) if prep_start is not None else None,
                        "PreparationMeters": distance(station >= prep_start) if prep_start is not None else None,
                        "DriveBands": {str(n): totals(drv > n/100) for n in (50, 85, 99)},
                        "SpeedBands": {str(n): totals(data["Kph"] > n) for n in (90, 100, 110, 120)},
                        "FirstOutwardStation": label_event(station, phase & (offset_rate > .40), dt),
                        "FirstCorrectionStation": label_event(station, phase & adjusting, dt),
                        "FirstFullDriveProbe": min((p["Station"] for p in certified), default=None),
                        "FirstStrongAccelerationStation": acceleration, "SettledStation": settled_at,
                        "PrepareStation": prep_start, "PrepareSource": "target-speed reviews" if preparation is not None else "motion estimate",
                        "DriveReducedStation": lower})
    return reports


EVENTS = {"GeometricExit": ("Geometric exit", "#333333", "|"),
          "ExitPhaseStart": ("Exit sector starts", "#3e5f91", "+"),
          "FirstOutwardStation": ("Outward motion", "#267a43", "^"),
          "FirstCorrectionStation": ("Roll/yaw/steer correction", "#98498c", "s"),
          "FirstFullDriveProbe": ("Full Drive probe passed", "#ea6b19", "D"),
          "FirstStrongAccelerationStation": ("Strong acceleration", "#be1f3b", "P"),
          "SettledStation": ("Settled motion", "#006dad", "o"),
          "PrepareStation": ("Next bend preparation", "#90541d", "v"),
          "DriveReducedStation": ("Drive reduced", "#514694", "X")}


def overlay(root, track, data, reports):
    base = columns(track["Geometry"])
    fig, axes = plt.subplots(4, 2, figsize=(14, 14), layout="constrained")
    xy = np.column_stack((data["X"], data["Y"]))
    norm = matplotlib.colors.Normalize(64, 94)
    keys, labels = [], []
    for ax, item, arc in zip(axes.flat, reports, track["Approaches"], strict=True):
        station = data["Station"]
        mask = (station >= arc["Entry"]) & (station <= arc["NextEntry"])
        path = xy[mask]
        edges = np.stack((path[:-1], path[1:]), axis=1)
        for side in ("Inner", "Outer"):
            ax.plot(base[side+"X"], base[side+"Y"], color="#777777", lw=.75)
        ax.plot(base["TargetX"], base["TargetY"], "--", color="#1d3557", lw=.85, alpha=.8)
        trail = LineCollection(edges, cmap="viridis", norm=norm, linewidth=2.1, zorder=3)
        trail.set_array(data["Kph"][mask][1:])
        ax.add_collection(trail)
        for field, (label, color, marker) in EVENTS.items():
            if item[field] is None:
                continue
            i = int(np.searchsorted(station, item[field]))
            collection = ax.scatter(*xy[i], c=color, marker=marker, s=35, zorder=5, linewidths=.8)
            if label not in labels:
                keys.append(collection)
                labels.append(label)
        for field, color, offset in (("Heading", "#b02a45", 0), ("Direction", "#126782", 4)):
            indices = np.searchsorted(station, np.arange(arc["Entry"] + 13 + offset, arc["NextEntry"] - 8, 24))
            ang = data[field][indices]
            ax.quiver(xy[indices,0], xy[indices,1], np.cos(ang)*5, np.sin(ang)*5, color=color,
                      angles="xy", scale_units="xy", scale=1, width=.0024, zorder=4)
        ax.set_xlim(path[:,0].min()-10, path[:,0].max()+10)
        ax.set_ylim(path[:,1].min()-10, path[:,1].max()+10)
        ax.set_aspect("equal")
        ax.set_title(f"Lap {(arc['Bend'] + 1) // 2} · bend {(arc['Bend']-1) % 2 + 1}", loc="left")
        ax.set_xlabel("Model X (m)")
        ax.set_ylabel("Model Y (m)")
        ax.grid(alpha=.15)
    fig.colorbar(trail, ax=axes, fraction=.026, label="Speed (km/h)")
    fig.suptitle("A225 accepted XY motion and both physical track boundaries\n"
                 "Dashed A225 guide · red chassis heading · blue velocity direction")
    fig.legend(keys, labels, loc="outside lower center", ncols=4, frameon=False)
    fig.savefig(root / "A225-xy-overlays.png", dpi=145)
    plt.close(fig)


def profiles(root, track, data, reports):
    fields = (("Kph", "Speed (km/h)"), ("ActiveDrive", "Active Drive"), ("Beta", "Sideslip (rad)"),
              ("Roll", "Roll (rad)"), ("Curvature", "Velocity curvature (1/m)"),
              ("Acceleration", "Tangential acceleration (m/s²)"))
    fig, axes = plt.subplots(len(fields), 2, figsize=(13, 13), sharex=True, layout="constrained")
    station = data["Station"]
    for i, (arc, m) in enumerate(zip(track["Approaches"], reports, strict=True)):
        use = (station >= arc["Apex"]) & (station <= arc["NextEntry"])
        x = station[use] - arc["Exit"]
        color = plt.get_cmap("tab10")(i//2)
        for k, (field, label) in enumerate(fields):
            ax = axes[k, i % 2]
            ax.plot(x, data[field][use], color=color, lw=1.0, label=f"Lap {i//2+1}")
            ax.set_ylabel(label)
            ax.grid(alpha=.20)
            if k in (0, 1) and m["PrepareStation"] is not None:
                ax.axvline(m["PrepareStation"]-arc["Exit"], color=color, lw=.7, ls=":")
            if k == 1 and m["FirstFullDriveProbe"] is not None:
                ax.scatter(m["FirstFullDriveProbe"]-arc["Exit"], 1, color=color, marker="D", s=14)
    for j in range(2):
        axes[0,j].set_title(f"Bend {j+1} and following ordinary straight", loc="left")
        axes[0,j].legend(ncols=4, fontsize=8)
        axes[-1,j].set_xlabel("Reference metres from geometric bend exit")
        for ax in axes[:,j]:
            ax.axvline(0, color="#333333", ls="--", lw=.7)
            ax.axvline(62, color="#999999", ls="--", lw=.7)
    fig.suptitle("A225 motion from apex through next entry\nDotted lines mark preparation, diamonds mark locally feasible full-Drive probes")
    fig.savefig(root / "A225-speed-attitude.png", dpi=145)
    plt.close(fig)


def audit(root):
    track = load(root / "track-and-reference.json")
    trajectory = columns(load(root / "A225-trajectory.json.gz")["Rows"])
    probes = load(root / "A225-full-drive-opportunities.json")["Cases"]
    reports = metrics(track, trajectory, probes)
    assert len(reports) == 8 and all(abs(x["ReferenceMeters"] - 62) < 1.e-6 for x in reports)
    write(root / "usable-acceleration.json", {"AnglesRadians": True, "Straights": reports})
    overlay(root, track, trajectory, reports)
    profiles(root, track, trajectory, reports)


def measured_straight(profile, exit_station, next_entry):
    d = columns(profile)
    valid = (d["Station"] >= exit_station) & (d["Station"] <= next_entry)
    if np.count_nonzero(valid) < 2:
        return None
    rows = {key: value[valid] for key, value in d.items()}
    dx = np.hypot(np.diff(rows["X"]), np.diff(rows["Y"]))
    dt = np.diff(rows["Time"])
    roll_rate = np.diff(rows["Roll"]) / dt
    yaw = rows["Yaw"][1:]
    steering = rows["SteeringRate"][1:]
    corrected = (np.abs(roll_rate) > .25) | (np.abs(yaw) > .23) | (np.abs(steering) > .25)
    lateral = np.abs(np.diff(rows["Offset"]) / dt) > .40
    strong = (rows["Acceleration"][1:] > 1) & (rows["Drive"][1:] > .50)
    return {"SampledTravelMeters": float(dx.sum()), "LateralChangeMeters": float(dx[lateral].sum()),
            "RollYawCorrectionMeters": float(dx[corrected].sum()), "StrongAccelerationMeters": float(dx[strong].sum()),
            "FullDriveSeconds": float(dt[rows["Drive"][1:] > .99].sum())}


def matched(root):
    stages = {}
    candidates = []
    for mode in ("screen", "refine", "pace", "reserve", "opening"):
        stage = load(root / f"{mode}-trials.json")
        rows = stage["Results"]
        if mode != "opening":
            candidates.extend((mode, row) for row in rows)
        safe = [t for t in rows if t["Complete"]]
        peaks = [t for t in rows if t["PeakKph"] is not None]
        stages[mode] = {"Count": len(rows), "Complete": len(safe),
                        "BestElapsed": min(safe, key=lambda x: x["ApexSeconds"], default=None),
                        "HighestPeak": max(peaks, key=lambda x: x["PeakKph"], default=None),
                        "HighestCompletePeak": max(safe, key=lambda x: x["PeakKph"], default=None),
                        "Thresholds": [{"Kph": kph, "Reached": sum(t["PeakKph"] >= kph for t in peaks),
                                        "Complete": sum(t["PeakKph"] >= kph for t in safe)}
                                       for kph in (100, 105, 110, 115, 120)]}
    ids = ["A-frozen", "C-07", "D-10", "E-13", "A-drive-2"]
    for metric in ("BestElapsed", "HighestCompletePeak"):
        candidate = stages["reserve"][metric]
        if candidate is not None and candidate["Proposal"]["Id"] not in ids:
            ids.append(candidate["Proposal"]["Id"])
    witnesses = {key: load(root / f"witness-{key}.json.gz") for key in ids}
    window = load(root / "screen-trials.json")
    begin, end = window["Exit"], window["NextEntry"]
    stats = {key: measured_straight(item["Profile"], begin, end) for key, item in witnesses.items()}
    for group in ("factorial", "factorial-apex"):
        base = load(root / (group + ".json"))
        prefix = "apex-" if group.endswith("apex") else ""
        for case in base["Cases"]:
            key = prefix + case["Trial"]["Proposal"]["Id"]
            source = load(root / f"{key}.json.gz")["Witness"]
            stats[key] = measured_straight(source["Profile"], begin, end)
    write(root / "comparison-summary.json", {"Stages": stages, "WitnessStraightProfiles": stats})

    fig, grid = plt.subplots(2, 2, figsize=(12, 8), layout="constrained")
    xy, speed, drive, tyres = grid.flat
    edge = columns(load(root / "track-and-reference.json")["Geometry"])
    for name in ("Inner", "Outer"):
        xy.plot(edge[f"{name}X"], edge[f"{name}Y"], color="#777777", lw=.7)
    xy.plot(edge["TargetX"], edge["TargetY"], ls="--", color="#999999", lw=.7)
    all_x, all_y = [], []
    for i, (name, w) in enumerate(witnesses.items()):
        a = columns(w["Profile"])
        color = plt.get_cmap("tab10")(i)
        label = f"{name} · {'completed' if w['Trial']['Complete'] else 'stopped'}"
        xy.plot(a["X"], a["Y"], color=color, lw=1.55, label=label)
        all_x.extend(a["X"])
        all_y.extend(a["Y"])
        x = a["Station"] - begin
        speed.plot(x, a["Kph"], color=color, lw=1.2)
        drive.plot(x, a["Drive"], color=color, lw=1.2)
        tyres.plot(x, a["Fx"], color=color, lw=1.2)
        tyres.plot(x, a["Fy"], color=color, lw=.9, ls=":")
    xy.set(xlim=(min(all_x)-7, max(all_x)+7), ylim=(min(all_y)-7, max(all_y)+7), xlabel="Model X (m)", ylabel="Model Y (m)")
    xy.set_aspect("equal")
    for ax, label in ((speed, "Speed (km/h)"), (drive, "Active Drive"), (tyres, "Tyre Fx and dotted Fy (N)")):
        ax.set(xlabel="Reference metres from geometric exit", ylabel=label)
        for line in (0, end - begin):
            ax.axvline(line, color="#888888", lw=.65, ls="--")
        ax.grid(alpha=.22)
    xy.legend(fontsize=8, loc="best")
    fig.suptitle("Identical reached apex · verified steering and Drive counterfactuals")
    fig.savefig(root / "matched-lines-and-forces.png", dpi=145)
    plt.close(fig)

    fig, ax = plt.subplots(figsize=(11, 5), layout="constrained")
    colors = dict(screen="#266c9b", refine="#665191", pace="#ad3f61", reserve="#308060")
    for mode, color in colors.items():
        for complete in (False, True):
            rows = [r for stage, r in candidates if stage == mode and r["PeakKph"] is not None and r["Complete"] is complete]
            if rows:
                ax.scatter([r["PeakKph"] for r in rows], [r["End"]-end for r in rows], c=color,
                           marker="o" if complete else "x", alpha=.62, label=mode if not complete else f"{mode} completed")
    ax.axhline(0, color="#555555", lw=.7, ls=":" , label="Next bend entry")
    for kph in (100, 105, 110, 115, 120):
        ax.axvline(kph, color="#999999", lw=.5, ls="--")
    ax.set(xlabel="Observed ordinary-straight peak (km/h)", ylabel="Final station past next bend entry (m)",
           title="A straight peak only qualifies after the entire next bend and 22 m")
    ax.legend(ncols=3, fontsize=8)
    ax.grid(alpha=.19)
    fig.savefig(root / "peak-versus-complete-bend.png", dpi=145)
    plt.close(fig)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--matched", action="store_true")
    options = parser.parse_args()
    if options.matched:
        matched(options.root)
    else:
        audit(options.root)
