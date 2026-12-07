# Study #237 H56-R — Reduced-order roll and linked exit continuation

The exact-C **98.39 km/h** recovery state reached the exit-plus-22 m marker legally, then ran out of outside clearance before a fresh command could activate. Preparing earlier and letting the bike settle produced the best complete linked result, **17.968 s** from the original B-root and a **95.36 km/h** second-straight peak. No new history met the complete-bend-and-recovery gate above 105 km/h.

The compact coupled roll–yaw model with a physical boot contact completed the historical **0.65 s powered slide** at 5, 10 and 20 ms. At 10 ms it stayed within **4.26°** of exact C during that slide. It still missed the independent steering gate. Keep exact C as the experimental reference and advance **R2 + boot** as the smallest tested combination that matched the established slide. Keep it opt-in and out of full-race optimization until the turn-response gate passes. [Matched trajectories and response plots](../../../data/experiments/speedway237/performance.png) · [Evidence index](../../../data/experiments/speedway237/README.md)

## Frozen references and physical exit states

Study #237 starts at `f36d8cac607fe9a1e309d4c7812e967c2fa1e161`. Exact C nominal refine-10, B-100-0, B-root-2-08, Prior-exit-2-16 and the stock #229 limit-17-875 all replayed with identical accepted schedules, states, dynamics and endpoints. The recorded R0 digests also matched on all 18 inherited cases at each of the three meshes, including launch, the 109.97 km/h steering pair and the powered slide. Each historical configuration was loaded separately. The aligned 80 km/h coast was remeasured on an equal accepted horizon. [Exact C reference receipts](../../../data/experiments/speedway237/exit/references.json) · [Mechanical replay and timing receipts](../../../data/experiments/speedway237/mechanics)

B-root-2-08 keeps its 102.24 km/h initial straight, 88.35 km/h entry, 66.59 km/h minimum, 91.04 km/h exit and 98.39 km/h recovery in 9.213 s. Canonical telemetry records the first accepted step crossing each spatial marker and the next legal controller review separately. The physical state, active command, applied forces and FIFO remain available at both. No state was interpolated or reset to create a fork.

| Fork | Speed at physical crossing (km/h) | Review station (m) | Review speed (km/h) | Outward velocity (m/s) | Static outer footprint (m) | Front support (N) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Exit −12 m | 77.71 | 564.53 | 78.79 | −1.65 | 3.75 | 263 |
| Geometric exit | 91.09 | 576.19 | 91.62 | +3.02 | 2.81 | 203 |
| Exit +5 m | 93.30 | 580.79 | 93.34 | +2.72 | 2.27 | 473 |
| Exit +10 m | 94.47 | 587.03 | 94.92 | +2.59 | 1.62 | 432 |
| Exit +15 m | 96.19 | 591.80 | 96.63 | +2.51 | 1.16 | 419 |
| Exit +22 m | 98.39 | 598.28 | 98.54 | +2.27 | 0.596 | 507 |

The +22 m review has no pending commands and only 0.096 m of static margin above the required 0.50 m. The existing active command takes it to a direct swept-boundary refusal **8.4 ms before** the earliest new activation. The other five review roots remain legal for the first 50 ms. This result rules out correcting the unchanged +22 review with a newly issued command under the existing delay. It permits earlier preparation and other physically reached exit histories. B-100-0 was slower at its corresponding review, about 81.73 km/h, with only 1.32 m/s outward velocity and 0.760 m static outer-footprint clearance. Its late refine-10 restart completed the following bend. The speed advantage of the improved exit was accompanied by a large consumption of recovery space. [Exact crossings, review states, FIFO and pre-activation runs](../../../data/experiments/speedway237/exit/forks.json.gz)

## Linked exact-C search

Arm A resumes the unchanged refine-10. Arm B directly mutates the actual requested steer, Drive, posture and boot actions around matched warm continuations. Arm C uses measured roll, roll rate, road-relative velocity heading and outward motion to issue direct actuator requests. Arm D begins before the improved exit or in its first 5 m, and adjusts line, acceleration, posture and release. A separate 60-proposal recourse uses the physically settled A-0 carrier after its safer exit and tries both direct pulses and amended inverse requests. Every candidate starts or branches from accepted motion and executes the original exact C plant and activation clock. Timed linked comparisons run from the original B-root at station 417.118 m through the following bend’s exit plus 22 m.

| Cohort | Unique histories | Complete linked | Highest observed next straight (km/h) | Best linked time (s) |
| --- | ---: | ---: | ---: | ---: |
| A · refine-10, both carriers | 12 | 4 | 98.74 | 18.197 |
| B · direct actuator continuation | 69 | 4 | 103.05 | 18.165 |
| C · direct state feedback | 60 | 0 | 110.18 | — |
| D · earlier preparation | 60 | 0 | 107.36 | — |
| Settled recourse · on A-0 | 60 | 23 | 107.47 | **17.968** |

The best refined continuation from the improved before-exit root, A-0, took 18.197 s at a 92.80 km/h next-straight peak. The equivalent old B-100-0 restart took 18.203 s at 92.73 km/h. B-18 saved 0.031 s over A-0 while keeping the same straight peak. Settled-27 saved 0.229 s over A-0, raised the next peak to 95.36 km/h and kept 0.915 m boundary and 10.66 mm hard-part clearance. The lower-risk carrier had already reached the original recovery marker in 9.266 s, versus 9.213 s for the 98.39 km/h prefix, illustrating the cost of the safer exit and the larger subsequent gain. [Unmodified restarts](../../../data/experiments/speedway237/exit/refine) · [Direct perturbations](../../../data/experiments/speedway237/exit/B) · [Settled recourse](../../../data/experiments/speedway237/settled)

| Complete exact-C route | Following straight peak | Entry | Bend minimum | Exit | Exit +22 m | Linked path | Linked tyre loss |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A-0 | 92.80 | 83.48 | 65.48 | 74.02 | 87.91 | 395.29 m | 62.41 kJ |
| B-18 | 92.80 | 83.48 | 65.58 | 75.25 | 91.43 | 395.37 m | 64.40 kJ |
| Settled-27 | **95.36** | **87.13** | **65.83** | 74.28 | 88.69 | 393.71 m | 64.75 kJ |

Speed values in this table are km/h. C-30 reached 110.18 km/h but failed the swept boundary before entry, at 610.96 m. D-54 reached 107.36 km/h, entered at 102.69 and reached station 667.79 m, about 30 m into the bend. Its last accepted sweep was still legal before the next swept-boundary refusal. Its early bend speed never fell below 90.12 km/h on the accepted portion. The 110 peak and partial high-speed bend expose different downstream failure points. The ranges above 115 and 120 km/h were never reached in this linked campaign. No new run qualified above 105 or 110 km/h. [State-feedback endpoints](../../../data/experiments/speedway237/exit/C) · [Early preparation and D-54](../../../data/experiments/speedway237/exit/D)

The stock #229 limit-17-875 still reproduces 100.99 and 102.49 km/h straight peaks. Its historical window time is 20.834 s. Across the same spatial markers as this study it took 17.834 s, from a different reached state and physical configuration. The 17.968 s exact-C result is an improvement over the same-model controls. It does not beat that historical two-straight witness. [Replayed stock comparison at common markers](../../../data/experiments/speedway237/analysis.json)

The study uses the #236 physical-width convention. Each footprint record separates static outer clearance, swept lower bound, outward velocity and tangential acceleration. Among independently replayed exit candidates the longest useful corridor was **3.85 m** in D-03. D-54 registered **2.01 m** and initiated its largest Drive reduction at 608.30 m and 105.81 km/h, with its centre at **86.44%** of physical width. The quickest completed candidates measured zero useful metres under the declared conjunctive corridor rule. The 15–25 m corridor remains unqualified. [Swept and outward profiles](../../../data/experiments/speedway237/exit/D)

## Coordinate mapping and first divergence

The attitude convention is `Rz(yaw) Ry(−pitch) Rx(roll)`, with positive pitch nose-up. The world angular-velocity contribution of roll points along the pitched body-forward axis. The contribution of pitch points along negative yaw-left. In a yaw-only forward/left/up basis the three components are `cos(pitch)·rollRate`, `−pitchRate` and `yawRate+sin(pitch)·rollRate`. R0 used the opposite sign in its body-rate roll conversion, treated the vertical component as yaw rate, and rebuilt angular velocity from only horizontal heading and world-up. It also replaced the reached COM height with its support approximation and omitted the incoming vertical velocity from patch kinematics.

R1 maps actual Euler rates, height and vertical velocity once at the fork, retains body-relative rider displacement and rate, and reconstructs the spatial contact velocities from those generalized rates. The crank and wheel coordinates stay as spin relative to the frame, so the body angular component is subtracted at import and restored in the angular-momentum calculation. Initial front/rear patch locations, velocities and gaps then agree to floating-point tolerance. With R0 the initial front patch velocity differed from C by 0.02274 m/s at 109.97 km/h and 0.22012 m/s in the 119.90 km/h case. The mapping audit compares before any integration. The independent kinematic round-trip tests also compare quaternion stepping against `ω × axis`. [Initial patch, body/world and rotor mapping receipts](../../../data/experiments/speedway237/mechanics/positive-steer-pair.json.gz) · [High-pitch mapping case](../../../data/experiments/speedway237/mechanics/120-kph-preparation.json.gz)

The first accepted moment probe finds a mismatch even before the delayed steer can act. In the 109.97 km/h pair the exact C initial roll acceleration was +1.515 rad/s², versus roughly −0.16 for R1 and −0.02 for R2. The remaining force, support and reduced-inertia terms differ even at the correctly mapped state. At 100 ms from request, R2 has only about 0.14° roll-angle error but carries about 181 N more front normal force than C. The large roll difference accumulates after this point. R1’s 0.50 s roll error is 28.20°, essentially the 28.23° of R0. Correcting coordinates removes an identifiable initial inconsistency but leaves the dominant later error. [20–500 ms matched response, before and after the activation clock](../../../data/experiments/speedway237/mechanics/mechanical-results.json)

## Compact rotational, load and boot variants

R2 projects angular momentum balance onto roll and yaw. It transports the basis axes, retains the locked-coordinate inertia from rider displacement, subtracts relative rider acceleration and rotor angular-momentum transport, and solves a symmetric positive-definite 2 by 2 matrix. The existing roll damping enters as a passive resisting moment. The audit separates front and rear lateral moments, vertical contact moments, the boot reaction, rear and crank angular-momentum transport, and frame and rider contributions. Gravity has zero moment about the total COM. The exact C configuration has no independently spinning front rotor enabled, so the front-rotor gyro term is zero here. This formulation retains the physical coupling without restoring the full spatial support solver. [Sharp’s original roll–yaw–steer analysis, for physical context](https://journals.sagepub.com/doi/10.1243/JMES_JOUR_1971_013_051_02) · [Measured projected terms and isolation tests](../../../data/experiments/speedway237/rotation)

| Variant | Isolated change or combination | 0.50 s positive-steer roll error | Historical powered slide |
| --- | --- | ---: | --- |
| R0 | Frozen #236 | 28.23° | Stops at 0.43 s |
| R1 | Rate and patch mapping | 28.20° | Stops at 0.44 s |
| R2 | Corrected rotational and rotor coupling | **8.51°** | Accepts 0.65 s, 52.41° max error |
| R3 | Mapped unilateral wheel load and heave | 28.75° | Accepts 0.65 s, 25.60° max error |
| R4 | Mapped simplified boot | 28.20° | Accepts 0.65 s, 7.87° max error |
| R5 heave candidate | R2 + unilateral wheel load and heave | 12.48° | Accepts 0.65 s, 24.70° max error |
| R5 heave + boot | R2 + heave + boot | 12.48° | Accepts 0.65 s, 33.76° max error |
| **R2 + boot, selected minimal combination** | R2 + unilateral boot, without heave | **8.51°** | **Accepts 0.65 s, 4.26° max error** |

The positive-steering pulse’s time-integrated absolute roll error fell from 0.05584 rad·s in R0 to 0.02130 rad·s in R2. Removing only rear-wheel gyro transport raised the final error in that pulse from 8.51° to 25.29° and yaw error from 0.55° to 2.38°. Removing crank transport raised roll error to 9.90°. Removing the off-diagonal inertia term changed that low-pitch case by less than 0.01°, and its effect was also small in the tested 120 km/h and held curved roots. The evidence supports retaining rear gyro transport and shows a smaller crank contribution. It does not make the cross inertia the primary discrepancy. Rear gyro removal did improve the short roll metric in one 120 km/h case, while worsening its yaw error. [Same-input coupling ablations](../../../data/experiments/speedway237/rotation/isolated-coupling.json)

R3 and the heave combinations use wheel-gap compliance and nonnegative wheel support, with an effective vertical response and pitch state. They can accept more histories than R0. The heave candidate completed 14 of 25 matched 10 ms cases versus four for R0, and reduced the median common-interval maximum roll error to 5.83° from 17.94°. The positive-steer case and some 120 km/h load changes remained worse than in R2. This does not justify adding heave to the minimal slide configuration. The simpler R2 + boot selection is evidence for one mechanism, with the heave combination retained separately for further load and exit validation. [18 inherited and seven independent mechanical cases](../../../data/experiments/speedway237/mechanics/mechanical-results.json)

The boot uses the existing foot path, actual ground gap and local contact velocity. It is unilateral, dissipative and capped in normal support. Leg and torso commands share force and power limits. Where wheel heave is absent, the boot support is deducted from the wheel load budget. It applies zero force in the high-speed steering pair. During the established slide, C used **35.9 N·s** of boot normal impulse. R2 + boot reproduced **32.1 N·s** at 10 ms and stayed within **4.27°, 4.26° and 4.60°** at 5, 10 and 20 ms respectively. With no boot, the R2 slide reached the clock but missed the roll response by 52.41°. The comparison shows why the boot matters when the shoe is carrying load. It provides no benefit in the airborne-foot perturbation and is not sufficient by itself. In the independent boot-loaded curve even R2 + boot stopped early. Neither the turn-response objective nor the full reduced bend qualified, so no expensive reduced full-race or outside search was launched. [Boot impulse, complete slide and mesh checks](../../../data/experiments/speedway237/rotation/coupled-boot-mesh.json) · [Independent boot-loaded state](../../../data/experiments/speedway237/mechanics/held-boot-load.json.gz)

## Equal-horizon computation

Each workload was timed with the same accepted horizon per repetition and the original 50 ms command activation. At 10 ms the minimal coupled-and-boot candidate used **1.063 s** thread CPU versus **4.719 s** for C on the 24 × 0.60 s coast. Allocation was **22.47 MB** versus **1,926.68 MB**. The 237 remeasurement of R0 used 1.328 s and 20.05 MB. Workloads retain variant-by-mesh mechanics and geometry timers. Processor-level CPU resolution makes the shortest individual measurements coarse. The geometry checks dominate the reduced plant's coast wall time.

| Accepted case | Simulated horizon × repetitions | C thread CPU (s) | R0 at 10 ms (s) | R2 + boot at 10 ms (s) |
| --- | ---: | ---: | ---: | ---: |
| Coast | 0.60 × 24 | 4.719 | 1.328 | 1.063 |
| Straight acceleration | 0.60 × 6 | 1.031 | 0.266 | 0.250 |
| Standing launch | 1.80 × 6 | 4.297 | 0.844 | 0.844 |
| Countersteer pair | 0.50 × 6 | 0.484 | 0.047 | 0.047 |
| Common accepted powered-slide prefix | 0.40 × 6 | 0.391 | 0.125 | 0.125 |

The timing inputs are frozen command sequences, so controller CPU is zero in this comparison. For the representative coast, R2 + boot used about 0.0068 s of measured mechanics wall time and 1.032 s of geometry wall time in the 10 ms implementation. It retained roughly **4.4×** the thread-CPU advantage over C on that workload. The shorter slide benchmark uses the common accepted prefix across variants and meshes. The separate 0.65 s model comparison provides the physical slide qualification. No complete reduced bend or race-level speedup follows from these timings. [Exact C and R0–R5 workloads](../../../data/experiments/speedway237/mechanics/same-host.json.gz) · [Focused R2 + boot measurements](../../../data/experiments/speedway237/cost/same-host.json.gz)

## Force-envelope recheck

The #236 envelope was re-evaluated from the actual XY samples of all 36 lines. Segment headings were unwrapped, and signed curvature was recomputed from adjacent heading changes over midpoint arc length. Maximum mismatch with the archived signed curve was below numerical tolerance. The flat bound retains the original weight-based force circle and its assumed 90% use of the remaining combined-force reserve. The 6% bank case remains hypothetical. The official venue dimensions do not provide measured bank and contact forces along these trajectories. [Official Motoarena venue geometry](https://ekstraliga.pl/en/2se/teams/1/2026/info) · [Signed curvature and force recheck](../../../data/experiments/speedway237/envelope-recheck.json)

Across the optimistic lines, the entry-to-apex sampling window called for peak net tangential deceleration of **2.53–2.55 kN**. Around **2.08 kN** of that peak demand was above the modeled closed-throttle contribution. The largest estimated use of remaining reserve was 90–91%, with the small excess from finite-difference and sample alignment conventions. The qualified B-root-2-08 observed about **0.59 kN** peak net deceleration in the corresponding window, the A-0 following bend about **0.41 kN**, and the R2 + boot local powered slide about **0.01 kN**. The reduced slice demonstrates controlled positive-drive sliding and does not sample a rapid high-speed speed-reduction maneuver. Vehicle acceleration, lateral demand and remaining tyre budget are saved by sample so those operating conditions remain visible. The high-peak paths exercising combined lateral and longitudinal demand have not demonstrated the required early roll and direction changes while preserving clearance. A finite failed search supplies a qualification gap, not a proof of universal physical infeasibility.

## Eight findings

1. **Can the 98.39 km/h state qualify the next straight above 105 or 110 km/h?** No new linked candidate did. The unchanged +22 m review hits the swept edge before a new command can act. Preparing earlier produced the 95.36 km/h complete next straight and improved the linked time.
2. **Why did R over-roll?** R0 mixed Euler rates with components of world angular velocity. Mapping correction fixed the initial patch kinematics. The larger later error came from missing or inconsistent rotor transport and reduced rotational force balance, with residual load and rider-support error.
3. **Which terms matter?** Rear-wheel gyro transport mattered most in the clean positive steering pulse. Crank transport had a smaller measurable effect. The projected cross inertia produced little change in the tested roots.
4. **Is boot contact necessary?** It was necessary for the best match to the boot-loaded slide in these trials. It has no role in the airborne-foot steer pair and does not qualify every held boot-loaded curve.
5. **What is the simplest credible reduced plant here?** R2 plus unilateral boot is the smallest tested setup that combines improved roll response with the established-slide match. Its preserved simple load model still needs independent validation in wheel-unloading and curved cases.
6. **Can R complete the slide and a full bend?** It completed the matched 0.65 s controlled slide within 5° at all three meshes. The separate turn gate failed, so a full reduced bend is unqualified.
7. **How much speed advantage remains?** About 4.4× lower total thread CPU on the equal, fully accepted 14.4 s coast workload. Other equal workloads also ran faster locally. The result gives no full-race speedup estimate.
8. **What should advance?** Keep exact C and refine-10 as the experimental comparator. Use earlier-settled exact-C states for high-speed continuation work. Continue R2 plus boot as a default-off development branch, with turn response and independent boot-loaded recovery as the next gates.

## Reproduction and validation

Set `SPEEDWAY_BOX2D_NO_WORLDS=1`. Build `tools/speedway-h26/H26.csproj` in Release. Run `dotnet H26.dll roll-237 . <fresh-output> exit` and `mechanics`. The `rotation` and `cost` stages take the mechanics directory as their final argument. The `settled` stage takes the `exit/refine/A-0.json.gz` tape. Use separate output folders. `results237.py` verifies the published replay digests and evidence hashes. `plot237.py` regenerates the visual comparisons.

The Release experimental driver built with zero warnings and errors. The model selection retained the 80 parent outcomes and passed four new coordinate, patch and matrix invariants, giving 74 passes and the same ten expected Box2D guards. Native Box2D qualification is separate. H25 remains the default. The branch is published unmerged and the existing hosted workflow configuration is unchanged. [Regression receipt](../../../data/experiments/speedway237/regression/model.trx) · [Hosted CI configuration](../../../.github/workflows/ci.yml)

## Independent replay and activation-delay audit

The published implementation at `4fc98293384b7bc123d2653d2c9f70baf835bbe3` was retained as the comparison point. The new stage forks at each legal review from 12 m before first bend exit. It propagates the exact plant through the 50 ms reaction delay with the active command and the irrevocable FIFO. Each overlapping accepted substep strictly before activation is compared with the archived state, force probe and integration plan. The B-root tape was extended by 100 ms using its existing commands after verifying that all originally accepted states were preserved. Reviews on successful tapes with fewer than 50 ms of recorded motion remaining were excluded.

| Tape | Reviews | First blocked review (m) | Speed there (km/h) | Static outer clearance (m) | Outward speed (m/s) | Rejected candidate ends before activation (ms) |
|---|---:|---:|---:|---:|---:|---:|
| B-root-2-08 | 25 | 598.28 | 98.54 | 0.596 | 2.27 | 7.19 |
| C-30 | 31 | 609.91 | 109.92 | 0.678 | 3.51 | 14.80 |
| D-54 | 73 | 667.78 | 90.13 | 0.519 | 9.75 | 46.88 |
| A-0 | 173 | None | | | | |
| Settled-27 | 169 | None | | | | |

Across 471 reviews, 12,586 substeps matched the archived history. Each of the three blocked windows reached a swept boundary refusal while a new review request was still inactive. Their immediately preceding reviews still reached the earliest possible activation time. That only establishes time for an earlier intervention to affect the motion. It provides no guarantee of a viable command from that earlier state. The accepted prefixes ended 8.44, 15.12 and 49.38 ms before activation, respectively. The table uses the later end time of the rejected step candidate. [Per-review states, pending commands and rejection probes](../../../data/experiments/speedway237/independent/reaction-front.json.gz)

Reproduce the delay audit with `dotnet H26.dll roll-237 . <fresh-output>/reaction-front reaction-front`. Use the same fresh parent directory for the `mechanics`, `rotation` and `cost` stages. Run `python tools/speedway-h26/recheck237.py data/experiments/speedway237 <fresh-output> <test-receipts> <evidence-output>` to compare those replays with the published evidence. The test directory must contain the selected Release MODEL regression as `model.trx` and `SharedWorldSpeedwayTests` with the world-construction guard unset as `native-control.trx`.

The independent run reproduced 25 exact-C receipts, 525 reduced runs, 35 rotational ablations and nine boot mesh checks. On the fully accepted 24 × 0.60 s coast benchmark, C used 4.953 thread CPU seconds and R2 plus boot at 10 ms used 1.141, a 4.34× ratio. Allocation was 1,926.67 MB and 22.47 MB respectively. The reduced run spent 0.007 s in mechanics and 1.111 s in geometry by wall clock. Controller CPU was zero for these frozen command tapes. Release MODEL repeated the 74 passes and the same ten Box2D guard rejections. All 20 native control tests passed with the guard unset. These tests exercise the existing native path. [Independent comparison](../../../data/experiments/speedway237/independent/summary.json) · [Raw timing receipts](../../../data/experiments/speedway237/independent/cost.json.gz)

GitHub returned zero Actions runs, check runs and commit statuses for the initial `4fc9829` publication on 7 December 2026 at 08:58 Warsaw time. The combined status was `pending`. The repository workflow triggers its push jobs on `main` and offers a manual dispatch for experiment branches. [Initial GitHub receipt](../../../data/experiments/speedway237/independent/initial-github-status.json) · [Hosted runs for this branch](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-237)
