# Study #226 H45-N — Deterministic Integration, Numerical Stability and Robust Motorcycle Dynamics

PROVISIONAL spatial MODEL experiment based on `2b46b96889cfa715fc221376b33fb54df6cf90a6`. H25 remains the default. Engine, gearing, grip, muscle force and power, wheel and shoe contacts, the frame model and the exact boundary geometry all retain the stock settings. Native Box2D is gated.

## Integration contract

The legacy online controller asked for a relative 60 ms window beginning at the latest accepted physical state. The old tape replay partitioned motion at the recorded request times, which could add a split at a checkpoint and truncate an otherwise whole 2.5 ms step. A command request determines when it enters the FIFO. Its **activation** determines when the model can change force. The two are separate events.

H45 implements two opt-in schedules over the same plant and exact clearance path.

- The absolute mesh uses integer picoseconds for scheduled edges, command requests and activations. It advances up to the next mesh edge and retains the midpoint solver's own subdivisions, steering stops and contact splits. The clock rounds only the scheduled time coordinate used for indexing. The accepted state and physical substep timing retain their original floating-point values.
- The declared-review schedule keeps the original absolute binary64 review times over a recorded prefix. Its later review times are computed from one immutable anchor and indexed 60 ms periods. Both execution and replay use the same absolute edge directly. Inside each review interval the solver uses the stock maximum step and keeps its contact and quadrature subdivision. The command queue carries ordered raw absolute activation times. If multiple commands have the same activation time, their prior FIFO order determines which active command the model applies.

Command-only replay computes its own step sequence and uses the recorded requests, activation times, seed and clock configuration. Step-schedule replay separately reads and checks the requested and executed durations, subdivision counts, clock edges and activation cursor produced by the first execution. Resumed execution starts from the full accepted state and the same irrevocable queue. No mechanical coordinate is rounded for equality.

This contract governs accepted plant propagation. The inherited controller continues to use its original short-window forecasts when choosing a command. Forecasts are counted as decision CPU and never substitute for a mechanically certified accepted step.

The fixed mesh gives the same 3650 accepted steps for the common prefix of A225, B615 and H43-476. Each terminates at **32.461555 m** on chassis-ground clearance. Same-input repeats, checkpoint continuation, alternate JSON indentation and recorded-step replay agree. This establishes reproducibility of that integration contract. The historical A225 and B615 tapes were feasible under their original timing, so the fixed mesh cannot be substituted for their declared review schedule and assumed to preserve their sporting result. [Fixed-clock receipts](../../../data/experiments/speedway226/determinism-summary.json)

The declared-review scheduler reproduced both archived nominal trajectories through two laps plus 22 m with complete state and step-count equality. For this test each archived request time is an immutable element of the supplied review schedule. The scheduler still derives all integration intervals, applies the FIFO, and checks every swept interval from the original seed.

| Archive | Accepted steps | Two laps (s) | With 22 m (s) | Exact boundary margin (m) |
| --- | ---: | ---: | ---: | ---: |
| H44 A225 | 24,627 | **35.539385** | 36.811885 | 1.91659 |
| H44 B615 | 24,790 | 35.700914 | 36.937087 | 0.61094 |

The step-schedule and serialized full-state checkpoint repeats match each archive. The live controller tests shown later use a declared review anchor only through the earlier carrier and generate their own later input payloads. [Declared-review matches](../../../data/experiments/speedway226/declared-review-alignment.json)

## Earliest historical divergence and amplification

| Legacy tape | Old online station (m) | Old full-root station (m) |
| --- | ---: | ---: |
| #224 475 | 1297.129 | 936.109 |
| #224 476 | 1297.115 | 970.902 |
| #224 477 | 1297.129 | 962.996 |
| #224 independently recorded longest | — | 970.902 |
| #225 A224 | 1297.121 | 800.672 |
| #225 A225 | 659.570 | 659.570 |
| #225 B615 | 659.559 | 659.559 |
| #225 D802 | 1297.116 | 785.360 |
| #225 B615 held 1 | 659.572 | 318.630 |
| #225 B615 held 2 | 659.566 | 240.257 |
| #225 B615 held 3 | 659.562 | 318.976 |
| #225 B615 held 4 | 659.562 | 317.594 |

For #224 475, accepted step 25,635 started at the exact same 45.38633393982069 s with identical mechanical state and active/pending inputs. The old online window extended to 45.43383393982070 s. Full-root replay inserted a request boundary at 45.388833939820685 s. The resulting requested and executed durations were 0.0025000000000000000 and 0.0024999999999977263 s, a difference of 2.27 fs. Both solves used 20 midpoint iterations and no subdivision. Their end positions differed by `4.55e-14 m` and momenta by `3.09e-12 kg·m/s`. Repeating the two step calls with the recorded starting state and their respective requested durations reproduces both outputs.

Fresh B615 holdouts 1 and 3 diverged before the H44 handoff. In both, the full-root split cut a nominal 2.5 ms step to 0.0024999999999995026 s while both midpoint solves still used 14 iterations. Nominal B615 also experienced a duration change, at accepted step 20,884. Its later same-time position difference remained only `2.4e-8 m` near the end. A numerical difference is therefore observable without every trajectory becoming materially different.

In eleven paired legacy traces, the first unequal requested interval precedes or coincides with the first unequal executed interval and state. Plan 476 is the case where they separate. The first request difference is at step 25,903, where both paths still execute the same 1.061253 ms physical substep. The first duration and state differences follow at step 26,607, near station 737.912 m, when replay cuts a 2.5 ms step by 2.27 fs. [Legacy outcomes](../../../data/experiments/speedway226/legacy-summary.json) · [Plan 476 first differences](../../../data/experiments/speedway226/H43-476-legacy.json.gz)

In the fixed legacy tape of 475, the first sampled same-clock discrepancy exceeded 1 mm after 10.20 s and grew to 1.18 m by the last same-clock sample. For B615 holdouts 1 and 3 it exceeded 1 mm after 7.68 and 7.80 s, respectively. Different subdivisions and substantially different wheel loads appear in those holdouts around 10.68 s. The initial source is the time partition. Subsequent steered, loaded motion amplifies it with the same command payloads, before the late contact and clearance branches separate. Nearest-time samples carry their timestamp offset and are excluded from these numerical thresholds. [Per-case first differing steps](../../../data/experiments/speedway226) · [Difference growth](../../../data/experiments/speedway226/legacy-divergence-growth.png)

In both fresh B615 examples the sampled position gap passes 1 µm by 5.76 s. The sampled difference in wheel normal load exceeds 0.01 N by 6.60 s, over four seconds before the first sampled inequality in subdivision counts. At 475 the gap passes 1 µm at 7.08 s and the wheel load discrepancy reaches 0.01 N by 7.92 s, with no unequal subdivision or wheel-contact flag in the aligned samples. The archived-tape comparison places the earliest observed amplification in the coupled loaded response. It does not isolate a single tyre, steering or support term inside that response.

## Swept hard-part intervals

Each reproduction starts at the complete last accepted state, with the original command tape and activation cursor. It names the lowest hard part at start, midpoint and end. The safety threshold remains strictly positive swept ground and at least 0.50 m to the swept track boundary on every accepted subinterval.

| Historical plan | Part | Old stock lower bound (mm) | Actual midpoint height (mm) | 1.25 ms lower bound (mm) | 0.625 ms lower bound (mm) | Bounded adaptive result (mm) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| #224 475 | Left peg | −0.853 | +5.646 | +1.878 | +3.252 | +1.878 |
| #224 476 | Left peg | −1.933 | +1.577 | unresolved | +0.518 | +0.109 |
| #224 477 | Right peg | −2.067 | +8.248 | +2.160 | +4.275 | +2.160 |

The 2.5 ms solver reproduces all three original rejected candidates exactly. Positive sample heights alone are insufficient for certification. Reintegrating the same local intervals with shorter steps yields positive continuous lower bounds at both the track edge and ground for each test. These are successful local certificates for the refined trajectories. The original 2.5 ms rejects were unresolved bounds, and the shorter certified intervals do not establish a complete race. Adaptive certification retries from the previous accepted state only for a refused swept bound when both endpoints satisfy the relevant static clearance. It uses the unchanged bound on every retry, with a finite depth and step floor. [Stock and subdivided intervals](../../../data/experiments/speedway226/swept-ground.json.gz)

## Airborne exit and landing

The old #224 sequence reproduces its historical rider travel termination at 746.225 m from either of two retained states before the event. The H45 fixed meshes repeat the same commands and active FIFO from 725.002 m and from 737.707 m. Positive upward center-of-mass momentum develops before both wheels lose load. From the first anchor, the integrated external vertical impulse up to the uninterrupted airborne interval is +244.79 to +244.83 kg·m/s. Vertical momentum reaches about +259 kg·m/s at station 738.25 m. The rear spring held about 17.79 J just before the launch, with 3.38 J in the front spring. The powered exit changes the wheel loads and pitch moment while the vertical tyre reactions and spring rebound provide the external upward impulse. Rider support exchanges internal momentum. It cannot create net lift.

In the longest interval with both wheels unloaded, the boot reaction is zero and vertical acceleration is −9.81 m/s². Pitch continues upward to about +0.3332 rad near landing. The rear gap compresses roughly 34.3 mm at recontact and the rear normal load peaks near 5.29 kN. The same event terminates on rider travel and reaches the 350 W power cap at every tested mesh. This repeatable launch and landing represent the mechanics of the current model.

On the 0.625 ms mesh the seat and pegs initially still carry load after wheel lift. All five rider pads are unloaded for 0.279 s within the uninterrupted flight, from about stations 739.005 to 744.033 m. After the rear tyre lands, the internal vertical pad reaction peaks near 3.63 kN at 744.946 m. Rearward rider speed reaches 5.14 m/s. The rider enters the travel envelope limit despite the pad impulse and active recovery at the power cap.

| Maximum step | First contiguous two-wheel flight (s) | Longest flight (s) | Peak vertical momentum (kg·m/s) | Peak rear load (N) | Travel refusal station (m) | Maximum integrated work error (J) |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 2.5 ms | 47.765183 | 0.292624 | 258.973 | 5287.1 | 746.214 | 0.00863 |
| 1.25 ms | 47.765198 | 0.292729 | 259.003 | 5289.1 | 746.239 | 0.00483 |
| 0.625 ms | 47.765203 | 0.292742 | 259.013 | 5290.6 | 746.251 | 0.00266 |

The start of the longest airborne interval varies by 20.1 µs across these three meshes. The old whole-bike launch diagnosis is not explained by contact-step oscillation. The number and timing of very short unload intervals, peak contact force and the final accepted travel sample do vary with resolution. Before and after contact, the saved rows record gap, gap rate, spring energy, damping work, external impulses, attitude and internal rider momentum. Maximum per-step linear and angular impulse residuals are below `8e-13 kg·m/s` and `1.1e-14 kg·m²/s` in the local convergence cases. [Airborne state, loads and energy](../../../data/experiments/speedway226/airborne-exit.json.gz)

## Matched full-Drive opportunities

All **17/17** physically reached #225 checkpoints still had a certified 240 ms full-Drive continuation under the fixed clock. All 51 stored action variants passed locally. The replay tracks the 50 ms physical activation lag and tests exact swept geometry. These brief reachable actions do not qualify the next complete bend. The complete-bend speed reference remains 95.63 km/h, and the historical 115.63 km/h straight diagnostic remains a separate result. No new broad speed optimization was run. [Matched Drive evidence](../../../data/experiments/speedway226/matched-drive.json.gz) · [Prior speed references](../../../data/experiments/speedway224/matched-speed-references.json)

## Mesh sensitivity and feedback

The three fixed-command 0.96 s mesh comparisons near stations 248, 307 and 399 m remain certified at 2.5, 1.25 and 0.625 ms. Terminal-station spans across the three meshes are 3.81, 2.02 and 0.43 µm locally. The corresponding launch-and-landing experiment shows a 37 mm span in the sampled travel-refusal station. The complete historical prefix changes much more under the fixed global grid than these local intervals do. Determinism within each integration contract and convergence between locally refined solves answer different questions.

Controlled perturbations change position, velocity, attitude, angular momentum and the next activation time. Rounding-scale offsets stay at roughly `4e-14 m` over both 0.96 s windows at stations 270 and 307 m when the integration schedule is held fixed. At 270 m, 0.02 m/s initial velocity error yields 17.17 mm residual position error with a fixed tape, 11.81 mm under H44 feedback and 11.81 mm under H45 feedback. A 0.4 mrad attitude perturbation gives 1.67, 1.14 and 1.12 mm respectively. After a 0.2 ms next activation delay, the position errors are 2.273 mm on the fixed tape, 0.0069 mm under H44 and 0.0364 mm under H45. H45's correction is active at that exit but is inactive in the tested 307 m window. All these local maneuvers complete their short horizons. The results show short feedback rejection of perturbations without a uniform advantage for the new damping. [Return-entry perturbations and mesh study](../../../data/experiments/speedway226/perturbations.json.gz) · [Ordinary-straight exit perturbations](../../../data/experiments/speedway226/exit-perturbations.json.gz)

H45 attenuates a steering correction only when the roll, roll rate, travel direction and ground reserve leave room. Near a hard part it keeps the physical inverse's available steering. A separate front-load and pitch-rate term can reduce requested Drive, and projected rearward rider travel can move the posture target forward within the stock envelope. Rear slip affects the strength of the intervention. All forces and work still come from the original plant and limited actuator.

Over the common 250–650 m interval, the total variation of actual steering angle on a 0.1 m resampled trace fell from 5.97 to 5.94 rad on A225, 8.56 to 7.84 rad on B615 and 9.39 to 6.64 rad on D802. The velocity-heading RMS error fell by 0.0001, 0.0004 and 0.0052 rad respectively. The yaw-rate RMS varied by less than 0.002 rad/s in each comparison. The reduction in steering variation describes the sampled motion over that interval and did not prevent the subsequent D802 refusal. [Steering and heading comparison](../../../data/experiments/speedway226/stabilization-comparison.json)

## Nominal laps and frozen starts

The fixed mesh reaches neither the original takeover nor an official four-lap attempt from its root. The 43 prior H44 support and sustain passes share this failed first segment. Replaying shorter feedback horizons from B615's independently reached 246 m state lets all eight candidate controls reach the 659 m marker with identical local online and root results. Those segments do not include the early lap. [Fixed-grid qualification](../../../data/experiments/speedway226/qualification.json) · [Anchored controls](../../../data/experiments/speedway226/feedback-summary.json)

Under the declared-review contract, all eight nominal cases start from the original balanced 40 km/h seed at station −64 m. The same previously recorded H41 carrier supplies the first 18.034 s until the scheduled takeover at absolute simulation time 19.273833939820797 s. Each controller generates its later commands from the reached state. The independent root execution integrates the whole history using only the seed, declared clock and command events, calculating its own accepted schedule. Four flying laps plus 22 m require at least 1297.115 m.

| Policy | Final station (m) | Accepted steps | Minimum swept boundary (m) | Minimum swept ground (mm) | Outcome |
| --- | ---: | ---: | ---: | ---: | --- |
| H43 A | 1297.122 | 45,819 | 1.817 | 3.360 | Four + 22 m |
| H44 A224 | 1297.121 | 45,317 | 0.735 | 3.360 | Four + 22 m |
| H44 A225 | 1297.130 | 46,610 | 1.917 | 3.360 | Four + 22 m |
| H44 B615 | 901.596 | 33,980 | 0.50005 | 2.827 | Swept track edge |
| H44 D802 | 1297.116 | 49,222 | 1.389 | 3.360 | Four + 22 m |
| H45 A225 | 1297.117 | 46,511 | 1.859 | 3.360 | Four + 22 m |
| H45 B615 | 902.706 | 34,028 | 0.50002 | 3.010 | Swept track edge |
| H45 D802 | 678.697 | 26,246 | 1.388 | 2.017 | Controller refused its roll forecast |

Each of the five completed cases has identical whole-run mechanical state, accepted schedule and dynamics digests across the nominal live run, independent command-only root replay and a fresh process. For frozen A225 the four flying laps took 70.847 s and the 22 m continuation ended at 72.113 s. The per-lap durations were 17.878, 17.654, 17.662 and 17.653 s. All five meet the original nominal linked test, including usable acceleration, the second bend and recovery. Their separate `FirstLater` indicator is false. Per-bend figures and seam states are included in each process receipt. The H45 modification extends B615 by 1.11 m before the same swept boundary gate and stops D802 far earlier after a roll forecast refusal. D802 with the original H44 policy completes the distance with 1.389 m of boundary reserve. These results do not support adopting the H45 modification as a general stabilization improvement. [Declared controller comparison](../../../data/experiments/speedway226/declared-feedback-summary.json) · [Frozen full-run process receipt](../../../data/experiments/speedway226/H44-A225-four-independent-process.json)

The first H45 D802 replay reshaped its final interval when it clipped the clock to the time of controller refusal. The final center differed by about `4e-14 m`. Replaying the same refusal as a stop after the final accepted step preserves the previously declared edge and reproduces all 26,246 accepted steps exactly. The live controller refusal remains at 678.697 m. [Clipped-clock comparison](../../../data/experiments/speedway226/H45-D802-refusal-time-clipped.json.gz) · [Refusal with preserved schedule](../../../data/experiments/speedway226/H45-D802-declared.json.gz)

The evaluation froze H44 A225 before running four fresh starts. The ordering was completion of four laps and then two. For same-horizon ties it used the terminal station of the first accepted step past the marker. That small overshoot is a deterministic tie breaker and provides no evidence of pace or better stability.

A separate declared-review recheck ran all 20 original #225 H44 support-screen cases that had reached four laps online. All **20/20** reached four laps plus 22 m from the same nominal equilibrium and matched their command-only root replays for every accepted step. Minimum swept margins across the set were 0.51309 m at the boundary and 2.522 mm above ground. A224 and A225 produced the same digests as their entries in the eight-policy comparison. The support screen was a nominal repeat and did not add fresh starts or change the frozen policy. Its mechanical history includes every accepted state for every case. The archived receipt for plan 246 also reproduced in a separate process and supplied its recovered history. [Support recheck](../../../data/experiments/speedway226/historical-support-summary.json) · [Plan 246 process receipt](../../../data/experiments/speedway226/historical-support-246-independent-process.json)

| Fresh start | Speed offset (km/h) | Lane offset (m) | Early activation shift (ms) | Final station (m) |
| --- | ---: | ---: | ---: | ---: |
| A | −0.08 | −0.026 | 1.5 | +0.659 |
| B | +0.12 | +0.031 | 2.6 | −0.305 |
| C | −0.15 | +0.040 | 3.7 | −3.389 |
| D | +0.17 | −0.049 | 4.8 | −3.191 |

All four fresh equilibria fail the chassis-ground envelope in the shared H41 carrier before the frozen A225 policy can issue a single review. The previous accepted left-peg height ranges from +1.33 to +1.97 mm. The rejected candidates have a left-peg height between −0.38 and −0.14 mm under the declared integration schedule. Each failure reproduces exactly from its new root, including in a fresh process. Nominal four-lap MODEL completion is established. Robust four-lap qualification fails at the carrier, and the fresh starts provide no post-handoff sample of A225 recovery. The inherited pace and clearance gates remain in force. [Frozen policy](../../../data/experiments/speedway226/declared-freeze.json) · [Four independent starts](../../../data/experiments/speedway226/declared-holdouts.json.gz)

## Runtime and qualification

The primary runtime benchmark used one worker with no other simulation or test jobs running. It repeated frozen H44 A225 from the nominal equilibrium, completed four laps plus 22 m, and independently confirmed the full trajectory from its commands. The measured integration covers the complete maneuver, including the H41 carrier. The measured controller CPU covers 960 live reviews after takeover. The recorded carrier contributes integration time and no current controller CPU. Offline search, the subsequent validation replay and archive generation are outside these CPU figures.

| P50 (ms) | P95 (ms) | P99 (ms) | Maximum (ms) | Over 50 ms | Controller CPU (s) | Integration CPU (s) |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 25.818 | 97.135 | 116.127 | 127.143 | 213 / 960 | 35.375 | 290.766 |

FAST50 fails. The measured post-takeover controller CPU is below 40 s. The separate 40–60 CPU-second full-race target remains unverified for a controller that also drives the carrier. Physical command activation stays 50 ms after issue regardless of measured computational latency. H45 qualifies the nominal mechanical MODEL trajectory under the original safety limits. The fresh starts prevent robust sporting qualification, and the flying starts plus taped carrier also leave native S unqualified. [Single-worker benchmark](../../../data/experiments/speedway226/runtime.json)

The Release tool build completed with zero warnings and errors. The same targeted local suite had 50 passing MODEL tests on the parent and 54 on H45. The ten tests that require native worlds hit the same explicit Box2D guard on both. The hosted workflow runs on main pushes, pull requests, schedule and manual dispatch. The exact final branch SHA and its hosted runs and check counts are verified when publishing. [Parent regression](../../../data/experiments/speedway226/parent.trx.gz) · [Current regression](../../../data/experiments/speedway226/current.trx.gz)

| Source of limitation | Demonstrated case |
| --- | --- |
| Time partition | Legacy review windows and request-time replay disagreed at the first differing step. A controller refusal must also leave the final integration edge intact |
| Conservative certificate | Three historical peg intervals had unresolved swept bounds at 2.5 ms. Bounded refinement established a positive margin locally |
| MODEL mechanics | The exit launch and rear landing persist on finer meshes. The rider reaches the active power cap and exceeds its travel budget |
| Carrier and line control | The archived H41 prefix drives all four fresh states into the chassis-ground envelope. B615 exhausts boundary clearance and H45 D802 refuses its forecast |
| Execution time | The completed A225 benchmark misses 213 decision deadlines |

## Reproduction

Run the Release `H26.dll` from the repository root with `SPEEDWAY_BOX2D_NO_WORLDS=1`. The executable takes `canonical-226 <checkout> <output> <mode> [arguments]`. The focused modes use the preserved #224 and #225 assets already in the repository.

| Mode | Output and argument |
| --- | --- |
| `legacy` | Recorded-state and original-window probes for the twelve comparisons |
| `determinism` | Three fixed-grid root runs with schedule, checkpoint and serialization checks |
| `align` | Declared-review tests of archived A225 and B615 |
| `process` | Replay a specified `*-process-input.json.gz` in a fresh process. Add `motion` to export the verified four-lap telemetry |
| `ground`, `airborne`, `matched` | Local mechanical reproductions with their original safety gates |
| `perturb` | Perturb B615 near 307 m by default. Pass `270` and a distinct output directory for the exit comparison |
| `feedback`, `qualify` | Fixed-grid feedback and historical qualification diagnostics |
| `feedback-aligned` | Eight nominal declared-review candidates, then freeze and evaluate four fresh starts |
| `feedback-aligned support-recheck` | Previous #225 support-screen candidates. Use a separate output directory. Optional plan IDs select individual candidates |
| `runtime` | Single-worker repeat from the equilibrium seed. Pass the primary declared-review output directory containing `declared-freeze.json` |

`verify226.py data/experiments/speedway226` checks the evidence and its SHA-256 manifest. The `--archive-motion` option packs every full accepted state from an unabridged four-lap archive, with station and pending command indices. The companion declared receipt carries the complete integration schedule, actual input tape and physical digests. The frozen witness also retains the unabridged per-step force, drive, slip and energy telemetry. [Evidence directory](../../../data/experiments/speedway226)
