# Study #228 H47-H — High-speed turn-in, early apex and competitive racing

H47-H is an opt-in MODEL study based on `c609a0557967ac7ef1ed18fd6acba2e84f0d83b0`. It retains the stock engine, gearing, tyre law, friction, 700 N rider force and 350 W power limits, physical steering, 50 ms command activation, unilateral contacts and the #226 canonical step schedule. Every accepted step requires positive swept hard-part clearance and at least 0.50 m swept boundary clearance. The default remains H25 and native Box2D worlds are gated.

## Reference and scoring

The reference recheck includes autonomous refine-10, opening-17, C-07, E-13, reserve-115-07, the three onset runs and both continuations from the fast exit. The isolated straight replay and the matched preparation replay share a continuously reached state. The latter peaked at 104.56 km/h, crossed the next entry at 94.53 km/h and then stopped on a controller roll forecast. The straight-only replay reached that same marker at 130.84 km/h. The refusal is a prediction from the steering controller. A negative candidate bound is separately recorded when the mechanically propagated step fails.

| #227 reference | Next apex (s) | Through next exit +22 m (s) | Ordinary peak (km/h) |
| --- | ---: | ---: | ---: |
| C-07 | 8.657 | 12.642 | 92.07 |
| E-13 | 8.619 | 12.493 | 92.41 |
| reserve-115-07 | 8.606 | 12.562 | 96.35 |
| apex-onset-40 | 8.591 | 12.584 | 97.03 |
| apex-onset-30 | 8.596 | 12.537 | 97.02 |
| apex-onset-0 | — | — | 97.03 |

Onset-30 was about 5 ms slower at the apex and 47 ms faster at the recovery endpoint than onset-40. E-13 had the fastest complete horizon among these named references. H47 sorts complete cases within each matched seed by total elapsed time to the following exit plus 22 m. Differences between a reached apex and a later checkpoint carry distinct origins and times and are never ranked against each other as if they were the same maneuver. [Reference replay receipts](../../../data/experiments/speedway228/references.json)

The successful early C guide has 8.861 m entry offset, 6.628 m apex offset, 8.564 m exit offset, apex station 38.400 m and 6.491 m exit settling. Its earlier outward transition reduces the heading and steering changes required on the straight. In #227, C-07 covered 25.69 m of the sampled straight with a significant roll, yaw or steering rate, compared with 59.33 m on A225. H47 retains A225, varies the early guide and also tests a wider-radius line with independent apex, tangent and settling parameters. The outcome metrics come from executed XY motion and velocity curvature. [Matched C-07 geometry and motion](../../../data/experiments/speedway228/C-07-reference.json.gz)

## Measured acceleration and preparation

The fixed #227 request for the C variant was a function of `PeakKph = 115`, `NextEntryKph = 77.8`, `Coast = 3.52 m/s²` and a 3 m preparation offset. We tested the coast assumption using matched physically reached states from the fast straight, the failed fast preparation and two complete C maneuvers. Each pose, active tyre state and queued request is identical within a comparison. The new request selects Drive 0%, 33%, 67% or 100% and holds the last submitted steering target or shifts it by ±0.045 rad within the stock steering range. The rider target is held for this diagnostic. The interval is 230 ms from issue. The fit uses measured longitudinal velocity change after physical activation. The coast bins keep only zero-Drive, unchanged-steering cases with at least 150 ms of accepted post-activation motion.

The revised controller combines that measured coast estimate with projected inward force from reached wheel loads. The projection bounds steering travel and uses the existing front force model with the observed rear, boot and drag contribution. It supplies a request target across downstream curvature rather than prescribing an entry velocity. The controller responds to the direction of the velocity vector, roll momentum, front unloading and rear wheelspin. It issues steering, Drive and rider posture through the original inverse controller and FIFO. Forecasts still use physical force and contact limits. The actual accepted motion is certified with the canonical integrator and strict swept geometry. [Force envelope data](../../../data/experiments/speedway228/force-envelope.json) · [Measured Drive, curvature and acceleration](../../../data/experiments/speedway228/measured-force-envelope.png)

All 204 pulses across 17 reached states retained at least 150 ms after the request activated. Zero Drive produced a median longitudinal acceleration of −0.41 m/s² and a span of −3.39 to +1.13 m/s² across all tested steering changes. At 33%, 67% and 100% Drive the corresponding medians were +1.69, +3.49 and +5.09 m/s². Holding steering on the faster positive-slip straight states, zero Drive initially still yielded +0.82 m/s² from 100.36 km/h and +0.53 m/s² from 110.23 km/h. The near-130 km/h continuation had −0.50 m/s². In already prepared and more curved states, holding steering yielded about −2.1 to −2.6 m/s² under zero Drive. These measurements include the physical evolution of wheelspin after activation. Zero requested Drive can coexist briefly with positive tangential acceleration.

For a 110 km/h approach to an 85 km/h entry, the fixed 3.52 m/s² arithmetic allocates about 53.4 m of deceleration. At 2.30 m/s² the same energy change takes about 81.8 m. Both figures illustrate the sensitivity of the old planning equation. They exclude steering and reaction time. The measured result makes the old fixed coast magnitude optimistic for these states. Its separate 77.8 km/h entry request can still suppress early straight Drive. The two influences are isolated with paired controls before assessing the full controller.

## High-speed turn-in

The 60 turn-in trials cover six physically reached speed bands and rewind each approach by up to 36 m. The trials carry the exact pre-existing command queue through the new review. A rewind starts earlier on the actual path and can yield a lower actual peak. The original source band and the new observed peak have separate fields in the telemetry.

| Source reached speed (km/h) | New peak with no rewind (km/h) | New speed at geometric entry (km/h) | First refusal |
| ---: | ---: | ---: | --- |
| 100.36 | 102.42 | 90.66 | Pending-command forecast exceeded the chassis-ground envelope |
| 104.66 | 106.63 | 96.00 | Swept hard-part forecast |
| 110.23 | 112.10 | 103.52 | Swept hard-part forecast |
| 115.46 | 117.18 | 110.59 | Swept boundary forecast |
| 120.37 | 121.84 | — | Roll forecast exceeded the chassis-ground envelope |
| 130.08 | 130.83 | 130.83 | Integrated swept boundary refusal |

Five rewound continuations reached the complete following bend and 22 m. Their actual peaks after the fork were below 97 km/h. The best such peak was 96.61 km/h, with an 83.42 km/h entry. One earlier branch from the nominal 120 km/h group kept an actual peak of 100.99 km/h, entered at 88.97 km/h and recorded 1.38 s of powered sideslip. It reached station 583.35 m, approximately 7.79 m after the exit, before the controller ran out of acceptable recovery candidates. Powered sideslip here means at least 35% active Drive and at least 0.10 rad absolute vehicle sideslip. It demonstrates physical slide initiation after natural deceleration on the approach. [All 60 turn-in trials](../../../data/experiments/speedway228/turn-in.json) · [Sorted replay witnesses](../../../data/experiments/speedway228/turn-in-promoted.json) · [Independent replay of turn-120-08](../../../data/experiments/speedway228/turn-120-08-exact-process.json.gz)

The straight can deliver the kinetic energy faster than the remaining path can redirect it. At a given radius, the required inward force grows with the square of speed. The pending steering and Drive commands continue for the 50 ms activation interval, and coasting can initially leave rear slip producing positive longitudinal acceleration. On the high-speed continuations the remaining front load, achievable inward force, actual travel direction and roll rate then limit how much curvature can be built inside the track envelope. Of the 55 incomplete turn-in trials, seven reached a direct swept boundary refusal. The other 48 ran out of controller candidates, usually on a hard-part, roll or pending-command forecast. The observed peaks above 105 km/h did not yield complete bends. The search establishes where these commands or forecasts failed, with 130.83 km/h as a direct geometry rejection. [Rejected trajectories and command schedules](../../../data/experiments/speedway228/turn-in-tapes)

## Whole-maneuver search and exit speed

The 66 whole-maneuver trials use three physically reached states at mid-bend, including two distinct laps of the autonomous refine-10 run. Eighteen completed. Geometry, Drive and the achievable next entry are free to differ. The wider-radius `whole-30` used an apex station of 41.18 m, a guide exit slope of 0.006 m/m and 10.75 m of settling. It completed from an 85.77 km/h exit on the matched reference root with 41.67 m of measured straight correction exposure. A225 under the revised force law in `whole-31` completed from an 86.19 km/h exit on autonomous lap three with 49.63 m of correction exposure. These controller and start combinations differ. The corresponding straight peaks were 89.77 and 88.90 km/h. Two early-C variants moved the apex to 31.75 m and 36.37 m and reached 86.11 and 86.16 km/h on exit from the fourth-lap root. The first stopped near the edge just beyond the exit. The second stopped on the following bend with a hard-part forecast. [Whole-maneuver trials](../../../data/experiments/speedway228/whole.json)

The exits near 78 and 82 km/h completed in `whole-43` (77.88) and `whole-01` (81.98). The wider-radius and A225 examples cover 85–86 km/h. A separate set of 60 linked continuations traced the prior D-line 88.32 km/h diagnostic exit back before the first apex. Eight completed the next bend and 22 m with that shared exit state. Their top straight peak was 95.95 km/h. A 90 km/h exit plus complete recovery and repeatable 85–90 km/h early-C exits remain undemonstrated. The completed faster exits favored a wheel-load and velocity direction that kept steering available on the following straight. Their station-indexed profiles and accepted command histories retain the individual traces. [Linked 88.32 km/h exit cases](../../../data/experiments/speedway228/linked.json) · [Whole-horizon rankings by seed](../../../data/experiments/speedway228/comparison.json)

Changing only the assumed coast term on the matched original C line reduced peak speed from 97.03 to 80.37 km/h and reduced entry speed from 87.97 to 78.48 km/h. The completed horizon became 0.690 s slower. On the other two reached roots the same coast-only substitution reduced peak by 16.61 and 16.56 km/h. It completed both horizons, while both constant-coast controls failed during entry. This isolates an optimistic deceleration assumption from the separate low entry-speed target. Correcting just the coast term made the envelope more restrictive by about 16.6 km/h. It improved nominal safety on the two alternate roots and did not yield a faster approach. The force-guided and linked trials change heading and preparation as well as requested Drive. [Matched envelope pairs](../../../data/experiments/speedway228/whole.json)

## Complete recovery after a 100.99 km/h straight

Fifty additional recovery trials branched at five complete, physically reached states along the following bend, 29–81 m beyond its entry. Each preserved the actual D-line exit, the straight and the `turn-120-08` approach up to its checkpoint, including the pending commands. At that point the live controller explored geometry, Drive, steering and independent rider posture. Twenty-five completed the whole bend and 22 m. These are continuations of one high-speed approach. Their diversity is in the downstream handling. The original turn trial retained 0.254 s of front unloading below 100 N and stopped about 7.79 m after the exit. The fastest new branch changed policy 40.17 m into the bend. Its total front unloading fell to 0.011 s, and the recovery was extended to the full 22 m. [All 50 recovery trials](../../../data/experiments/speedway228/recovery.json) · [Fastest exact process replay](../../../data/experiments/speedway228/recovery-01-exact-process.json.gz) · [Full states, force telemetry and replay schedule](../../../data/experiments/speedway228/recovery-01-replay.json.gz)

| Fastest complete local maneuver, `recovery-01` | Measured result |
| --- | ---: |
| Previous exit | 88.32 km/h |
| Ordinary-straight peak | **100.99 km/h** |
| Next entry / apex / bend minimum / exit | 88.97 / 71.38 / 67.75 / 85.79 km/h |
| Time / distance above 100 km/h | 0.282 s / 7.89 m |
| Time / distance above 110 and 120 km/h | 0 s / 0 m at both thresholds |
| Ordinary-straight mean active Drive / full Drive | 21.0% / 0.420 s |
| Entry to apex / apex to exit mean active Drive | 17.3% / 48.1% |
| Full Drive from entry through next 22 m | 0 s |
| Powered sideslip in following bend | 1.695 s |
| Peak absolute velocity-path curvature | 0.03263 m⁻¹ |
| Minimum swept boundary / hard-part clearance | 1.317 m / 4.84 mm |
| Time from the prior mid-bend to next apex | 8.506 s |
| Time from the prior mid-bend to following exit +22 m | **12.317 s** |

| Distance from previous exit (m) | 0 | 10 | 20 | 30 | 40 | 50 | 60 | 62 (entry) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Speed (km/h) | 88.32 | 97.21 | 100.26 | 97.59 | 94.89 | 92.24 | 89.56 | 88.97 |

The fastest linked control took 12.578 s on the same initial physical state, with 94.57 km/h as its straight peak and a quicker following exit of 87.93 km/h. `recovery-01` gained 0.261 s over the complete horizon even though it exited the next bend 2.14 km/h slower. C onset-30 and E-13 had separate prior roots. The higher peak and 12.317 s are local MODEL results, and the 4.84 mm hard-part reserve is small. The plot overlays the measured trajectories, speed, front load, roll and sideslip. [XY comparison and telemetry](../../../data/experiments/speedway228/turn-in-trajectories.png) · [Active Drive by sector](../../../data/experiments/speedway228/comparison.json)

## Autonomous transfer and frozen holdouts

The short crossover experiment starts both controllers on each of 16 reached states, using identical state, active command and pending request history within each pair. Both policies reached the 12 m endpoint in 15 pairs. At station 506 m the transferred reserve run had 473.8 N front load and a roll rate of +3.60 rad/s. On the successful local reserve run at the same station the front had 670.4 N and the roll rate was +0.03 rad/s. Starting on the transferred state, reserve exhausted roll-forecast candidates at 510.85 m and refine-10 rejected swept boundary candidates at 515.64 m. Both controllers reached past 518 m from the local reserve state. A late controller swap changed the failure mode. The transferred state had already developed roll momentum and reduced front loading before the swap. [Matched reserve/refine-10 crossovers with state, queue and decisions](../../../data/experiments/speedway228/transfer-matched.json.gz)

The new transfer accepts a handoff only after checking front load, velocity direction relative to the frame, roll, body rotation rate and hard-part clearance, then blends over 16 m. Three candidate policies were evaluated from the same physically balanced 40 km/h rolling start, with no archived commands. The measured-coast-only policy completed four laps at **73.626 s**, versus **71.569 s** for unchanged refine-10. The other two failed on orientation or roll forecasts. The separate periodic experiment used live D-line exit, high-drive, preparation and recovery stages on each applicable lap. The original and earlier switch timings produced recorded peaks of 98.78 and 93.99 km/h. Both failed before completing the fourth lap, at 511.76 m on a hard-part forecast and 1068.03 m on a roll forecast. Their computed commands replayed exactly. These trials show the local high-speed recovery has yet to transfer to an autonomous four-lap policy. [Nominal candidates](../../../data/experiments/speedway228/nominal-transfer.json) · [Periodic high-speed transfer](../../../data/experiments/speedway228/periodic.json)

The predeclared selection kept refine-10 after none of the three nominal candidates beat it. The selected policy was frozen before four fresh physical rolling starts with small speed and lateral offsets. Each used its own equilibrium and an empty command history. The lap metric excludes the first run-up and the last 22 m, both of which were executed. All four replayed exactly, including their stopping points.

| Fresh start | Speed offset (km/h) | Lateral offset (m) | Four-lap result |
| --- | ---: | ---: | --- |
| A | −0.13 | −0.034 | Complete, 71.443 s |
| B | +0.16 | +0.046 | Roll forecast, station 510.74 m |
| C | −0.22 | +0.068 | Complete, 71.433 s |
| D | +0.24 | −0.071 | Swept hard-part forecast, station 511.58 m |

The frozen baseline completed **2/4** fresh starts. The full performance finding is therefore limited to the nominal rolling MODEL baseline and two fresh runs. The 100.99 km/h recovery is a local MODEL pass only. A 60 s standing-start race, reliable autonomous repetition of the high-speed maneuver and native qualification remain open. [Pre-holdout freeze](../../../data/experiments/speedway228/freeze.json) · [Held cases and digests](../../../data/experiments/speedway228/held.json)

## Dedicated full-controller timing

The single-worker benchmark started the autonomous refine-10 controller at its original physical rolling equilibrium with zero archived commands. No competing simulation, build or test jobs ran during measurement. It completed four flying laps plus 22 m and reproduced the #227 whole-motion digest. Controller cost includes every review from the rolling root. Plant integration, offline search and evidence export have separate accounting.

| P50 (ms) | P95 (ms) | P99 (ms) | Maximum (ms) | Missed 50 ms | Controller CPU (s) | Integration CPU (s) |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 23.890 | 95.528 | 120.370 | 257.972 | 291 / 1272 | 45.531 | 285.359 |

Refine-10 meets the 40–60 CPU-second controller target for this complete flying MODEL run. FAST50 fails. The simulated 50 ms activation delay is independent of CPU and wall latency. The benchmark is a rolling MODEL witness and does not qualify the standing-start native race. [Uncontended benchmark](../../../data/experiments/speedway228/runtime.json)

## Reproduction and regression

Build `tools/speedway-h26/H26.csproj` on .NET 8. Run the study from the repository root with `SPEEDWAY_BOX2D_NO_WORLDS=1` and an empty output directory. Build and other workers should be idle during `runtime`. The stage runner writes immutable receipts and stops if a target receipt exists. Run `forces` before `references` to skip recomputing the pulse archives.

```text
dotnet <build-directory>/H26.dll turn-in-228 . <empty-output-directory> <mode>
```

After `runtime` and `references`, use `turn-in`, `whole`, `linked`, `recovery`, `transfer` and `periodic` in that order. The `trial` mode takes an additional path to a compressed trial tape. For an independent replay of the most informative failed and successful high-speed trajectories, pass `turn-in-tapes/turn-120-08.json.gz` and `recovery-tapes/recovery-01.json.gz` in separate runs. Use `plot228.py` with the output directory and the #227 `track-and-reference.json` to regenerate the charts. `verify228.py data/experiments/speedway228` verifies 236 archived command schedules, promoted state and end digests, exact-process replays, the held and periodic receipts, and the SHA-256 manifest. [Archive manifest](../../../data/experiments/speedway228/manifest.json) · [Evidence verifier](../../../tools/speedway-h26/verify228.py)

The experimental build had zero warnings and errors. The gated test selection produced 54 passes. The same 10 tests as the base failed with the explicit Box2D construction guard. This selection performed zero native construction. H25 remains the default. The branch is experimental and carries no merge. [Base test results](../../../data/experiments/speedway228/parent.trx.gz) · [Current test results](../../../data/experiments/speedway228/current.trx.gz)
