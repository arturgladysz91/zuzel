# Study #227 — Racing line and usable acceleration distance

This opt-in MODEL study starts from verified #226 commit `aae6ef6bd4ef6d9c52834dfb32dc93b22a2dc944`. It uses the same engine, gearing, tyre law, friction, rider force and power limits, steering limits, unilateral contacts, 50 ms command activation delay and stock spatial plant. Accepted steps require strictly positive swept hard-part clearance and at least 0.50 m swept boundary clearance. The H25 default remains in place. Native Box2D worlds are gated.

## Verified A225 trajectory

The audit reads all 46,610 accepted states of the independent #226 A225 witness. Four reference laps include all eight bends and all eight 62 m ordinary straights. The additional 22 m lies after that fourth-lap marker. The plots use actual XY samples and samples from the same world-frame physical boundaries. The dashed curve is the frozen A225 geometric guide. Before station 244.62 m the original run was driven by the H41 prefix, so the dashed curve serves as a reference there. Logged A225 reviews after takeover separately retain the projected target offset, actual Drive request and selected speed target. [XY overlays](../../../data/experiments/speedway227/A225-xy-overlays.png) · [Speed and attitude profiles](../../../data/experiments/speedway227/A225-speed-attitude.png) · [Track and recorded review targets](../../../data/experiments/speedway227/track-and-reference.json)

The table uses accepted-step duration and the XY length of each step, prorated at fixed reference-station crossings. These phase distances overlap. The lateral measure uses a 120 ms centered difference of track offset and a rate above 0.40 m/s. A roll, yaw or steering correction is counted when an absolute corresponding rate exceeds 0.25, 0.23 or 0.25 rad/s, respectively. The recovery measure counts either absolute sideslip above 0.045 rad or absolute contact slip above 0.17. Strong acceleration requires active Drive above 50% and tangential acceleration above 1 m/s². Settled motion uses absolute sideslip below 0.10 rad, roll below 0.20 rad, yaw rate below 0.23 rad/s, curvature below 0.011 m⁻¹ and front load above 200 N. Event markers require a 0.20 s continuous interval where applicable. These thresholds describe the handling trace and do not enter the acceptance rules. [Accepted-step force and motion telemetry](../../../data/experiments/speedway227/A225-trajectory.json.gz) · [Acceleration-distance measurements](../../../data/experiments/speedway227/usable-acceleration.json)

| Lap · bend | Travel (m) | Slip recovery (m) | Lateral motion (m) | Roll, yaw or steer correction (m) | Strong acceleration (m) | Straight peak (km/h) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 · 1 | 62.11 | 17.34 | 62.11 | 39.95 | 25.17 | 91.59 |
| 1 · 2 | 62.07 | 10.52 | 32.43 | 55.69 | 14.51 | 90.75 |
| 2 · 1 | 62.09 | 15.08 | 59.27 | 59.55 | 15.83 | 90.63 |
| 2 · 2 | 62.04 | 13.28 | 47.35 | 57.48 | 15.92 | 90.19 |
| 3 · 1 | 62.06 | 14.02 | 58.22 | 59.07 | 15.50 | 90.34 |
| 3 · 2 | 62.06 | 13.93 | 57.88 | 58.60 | 15.37 | 90.25 |
| 4 · 1 | 62.05 | 13.61 | 57.79 | 58.40 | 15.01 | 90.22 |
| 4 · 2 | 62.05 | 13.64 | 57.66 | 58.31 | 14.89 | 90.31 |

On lap two after bend one, speed crossed the geometric exit at 75.02 km/h, reached 89.34 km/h by +22 m and peaked at 90.63 km/h. The first 0.20 s settled interval starts 6.72 m after the geometric exit. The recorded preparation target begins at +14.59 m. The traveled path adds only 0.09 m over the 62 m reference, despite motion across approximately 3 m in total lateral offset. The opportunity cost of corrections is therefore mainly in the forces, heading and available time. The measured correction distances alone cannot establish that the corrections were unnecessary.

The full-Drive checks reuse reached states, booked commands, steering and rider inputs. Only the Drive fields on new requests change. Every accepted step uses the stock plant and strict swept clearance. The 240 ms checkout includes the 50 ms activation lag. A passing short test establishes a local opening, not a complete linked maneuver. At lap two bend one the first tested pass was 19.74 m before geometric exit. The early edge of the tested window was 20 m before exit, so the data bound the opportunity without locating its first possible metre. [136 matched full-Drive checks](../../../data/experiments/speedway227/A225-full-drive-opportunities.json)

## Matched apex-to-apex experiments

Family A keeps the A225 line. B uses a wider entry, inward apex and progressively outward exit. C puts the apex earlier and settles its outward motion sooner. D takes a later apex and varies the tangent of the outward exit. E varies the two bends independently. In each family the guide may move its entry, early approach, apex timing and position, exit distance, exit heading and settling phase. The executed locations and velocity curvature follow from steering, Drive and rider commands. Candidate ranking minimizes elapsed time to the next apex among runs that reach the following bend exit and complete another 22 m under the same swept geometry.

The first 66 proposals start on the same physically reached review near the first apex of lap two. In that screen the frozen A225 took 8.849 s to the next apex and 12.777 s through the required recovery. The asymmetric E-13 case took 8.619 s and 12.493 s, with a 92.41 km/h ordinary-straight peak. Earlier-apex C-07 and later-apex D-10 also completed the linked horizon. The highest observed peak in this screen was 105.35 km/h. A-drive-2 reached it with the original line and stopped inside the next bend. [Preliminary 66-proposal screen](../../../data/experiments/speedway227/screen-trials.json)

The downstream search begins 19 m before the first entry, so it can also change the first turn-in and apex through physical actuation. It measures elapsed time between the same two middle-of-bend reference markers and requires the same final recovery. The earlier-start results are compared with their own matched A225 control.
