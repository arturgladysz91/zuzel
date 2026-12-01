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

Five rewound continuations reached the complete following bend and 22 m. Their actual peaks after the fork were below 97 km/h. The best such peak was 96.61 km/h, with an 83.42 km/h entry. One earlier branch from the nominal 120 km/h group kept an actual peak over 100 km/h, entered at 88.97 km/h and recorded 1.38 s of powered sideslip. It reached station 583.35 m, approximately 7.79 m after the exit, before failing recovery. Powered sideslip here means at least 35% active Drive and at least 0.10 rad absolute vehicle sideslip. It demonstrates physical slide initiation while decelerating on a high-peak approach. Full recovery is a separate criterion. [All 60 turn-in trials](../../../data/experiments/speedway228/turn-in.json) · [Sorted replay witnesses](../../../data/experiments/speedway228/turn-in-promoted.json)

## Dedicated full-controller timing

The single-worker benchmark started the autonomous refine-10 controller at its original physical rolling equilibrium with zero archived commands. No competing simulation, build or test jobs ran during measurement. It completed four flying laps plus 22 m and reproduced the #227 whole-motion digest. Controller cost includes every review from the rolling root. Plant integration, offline search and evidence export have separate accounting.

| P50 (ms) | P95 (ms) | P99 (ms) | Maximum (ms) | Missed 50 ms | Controller CPU (s) | Integration CPU (s) |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 23.890 | 95.528 | 120.370 | 257.972 | 291 / 1272 | 45.531 | 285.359 |

Refine-10 meets the 40–60 CPU-second controller target for this complete flying MODEL run. FAST50 fails. The simulated 50 ms activation delay is independent of CPU and wall latency. The benchmark is a rolling MODEL witness and does not qualify the standing-start native race. [Uncontended benchmark](../../../data/experiments/speedway228/runtime.json)
