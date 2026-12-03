"""Compare two cheap translational forecasts against the accepted MODEL plant."""
import argparse
import math
import statistics
from pathlib import Path

from results232 import load, write


def xy(vector):
    return vector["X"], vector["Y"]


def compare(root):
    mass = load(root / "protocol.json")["Geometry"]["Mass"]
    cases = []
    for path in sorted((root / "pulses").glob("A-*.json.gz")):
        if "-dt" in path.stem:
            continue
        probe = load(path)
        accepted = probe["Accepted"]
        issued = probe["Archive"]["Seed"]["State"]["Time"]
        start = next(r for r in accepted if r["After"]["Time"] >= issued + .05 - 1e-10)
        x, y = xy(start["After"]["Center"])
        px, py = xy(start["After"]["Momentum"])
        vx, vy = px / mass, py / mass
        speed = math.hypot(vx, vy)
        tx, ty = vx / speed, vy / speed
        ax = start["Along"] * tx - start["Inward"] * ty
        ay = start["Along"] * ty + start["Inward"] * tx
        for horizon in (.06, .12, .24):
            target = min(accepted, key=lambda r: abs(r["After"]["Time"] - start["After"]["Time"] - horizon))
            dt = target["After"]["Time"] - start["After"]["Time"]
            if dt < horizon - .003:
                continue
            lx, ly = xy(target["After"]["Center"])
            cvx, cvy = x + vx * dt, y + vy * dt
            cax, cay = cvx + .5 * ax * dt * dt, cvy + .5 * ay * dt * dt
            cases.append({"Scenario": probe["Result"]["Scenario"], "Input": probe["Result"]["Input"], "Seconds": horizon,
                          "ConstantVelocityErrorMeters": math.hypot(lx - cvx, ly - cvy),
                          "ConstantForceErrorMeters": math.hypot(lx - cax, ly - cay),
                          "ConstantForceLateralErrorMeters": abs(ty * (lx - cax) - tx * (ly - cay))})
    rows = {}
    for horizon in (.06, .12, .24):
        subset = [r for r in cases if r["Seconds"] == horizon]
        rows[str(horizon)] = {"Count": len(subset),
                              **{k: {"Median": statistics.median(r[k] for r in subset),
                                     "Max": max(r[k] for r in subset)}
                                 for k in subset[0] if k.endswith("Meters")}}
    return {"Basis": "Measured prior midpoint force just before the new command becomes active",
            "Domain": "Translation only, with no shape, roll, contact or clearance certification",
            "Authoritative": False, "Summary": rows, "Cases": cases}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    root = parser.parse_args().root
    write(root / "forecast-errors.json", compare(root))
