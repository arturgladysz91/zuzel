# Study #239 H58-E — Sustainable cornering and dynamic throttle

The three-axis reduced plant completed a standing start, full Motoarena bend and 22 m of exit recovery in **15.997 s**. It entered at **60.10 km/h**, held at least **59.52 km/h** through the bend and reached **63.96 km/h** at the recovery marker. The same controller completed **four continuous circuits and eight bend recoveries** at each of 5, 10 and 20 ms. The reduced speed-band progression passed through **60 km/h** and stopped at **70 km/h**. Exact C remains the experimental reference. H25 remains the default. Branch `experiment/speedway-239` starts directly at `987097a196100d25bfc6890132902f067eed39df` and is unmerged. [Evidence index](../../../data/experiments/speedway239/README.md) · [Plots](../../../data/experiments/speedway239/response.png)

## Hard-part refusals

The archived activation histories reproduced all **640** stop reasons and state digests. The original classification contained 488 hard-part stops, 125 front-support stops, 26 swept-boundary stops and one orientation/travel stop. At the 488 first hard-part refusals, the lowest rigid capsule was always a footpeg. The labels came from the actual chassis capsules. The inner left peg extends to +0.215 m and the right peg to −0.280 m from the frame, both at −0.115 m frame height with a 22 mm capsule radius. Their height changes with roll and pitch, the frame position relative to system COM, and the rider displacement. The actual rider boot has a separate contact and footprint. [R2 interventions](../../../data/experiments/speedway239/audit/audit-R2-boot.json.gz) · [Pitch/heave interventions](../../../data/experiments/speedway239/audit/audit-pitch-heave.json.gz)

| Original plant | Hard-part stops | Left / right peg | Median absolute roll | Median rejected endpoint | History later reached peg limit |
| --- | ---: | ---: | ---: | ---: | ---: |
| R2 plus boot | 309 | 156 / 153 | 41.1° | +52.3 mm | 302 |
| Pitch/heave | 179 | 114 / 65 | 49.1° | +28.1 mm | 151 |

All 488 first refusals had positive clearance at both endpoints and at the seven intermediate probes. The old hard-part transport bound included motion irrelevant to peg height, particularly yaw, steering and leg movement. The new calculation uses the same dense interpolation and hard-part endpoints. Global yaw cancels from vertex height. The leg coordinate moves no rigid chassis vertex. Only the handlebar receives extra steering displacement. The maximum second derivative of height bounds the difference from the endpoint chord by one eighth of that derivative over the normalized step. Therefore the minimum endpoint clearance minus this bound certifies the entire step. The smallest certified margins at the original refusals were **3.51 mm** for R2 and **5.06 mm** for pitch/heave. The threshold stays strictly positive. The 0.50 m whole-footprint boundary certificate is unchanged.

With the tighter certificate and identical controls, **453 of 488** later reached the peg limit, with **445** already at or below zero at the rejected endpoint. The median gain before the next stop was **30 ms** in both models. Excessive roll and roll momentum remained the dominant physical failure. In the archived reduced states, flattening pitch or swapping the height proxy generally moved clearance by a few millimetres. The evidence records those coordinate substitutions separately from integrated trials, including each rejected step, chassis angular momentum, both wheel gaps and loads, vertical motion, boot position and reaction. The four targeted tapes also ran in exact C from the same reached state and activation FIFO. Exact C also reached a chassis envelope in the R2 held-curve case, while the two slide-initiation tapes ran out of lateral room in both models. [Targeted command-matched exact and reduced replays](../../../data/experiments/speedway239/references)

## Coupled mechanics and rider support

The compact three-axis solve retains body inertia, rider transport, rear-wheel and crank angular momentum, and the existing passive roll damping. It projects external patch moments onto the roll, nose-up pitch and yaw axes in one symmetric system. It also retains the pitch compliance term where the wheel is supported. The projected residual is checked in tests. No wheel load, velocity, lean or support is prescribed in the sporting runs.

The rider ablation replaces fixed bracing fractions with a relative-momentum equation. Wheel and boot loads enter through their opposite physical mass-weighted Jacobians. Another variant uses the existing compliant seat, peg and grip geometry and the boot-linked torso and peg reactions. The 700 N shared muscle-force cap and 350 W power cap still apply. The boot keeps its original unilateral support and dissipative friction. Its reaction, arm and work appear in telemetry. It carried zero normal force through the nominal 60 km/h bend and carried load in the independent boot-loaded replay.

| Plant | Positive pulse, max roll error | Historical slide, max roll error | Held boot load | Held exit, max roll error |
| --- | ---: | ---: | ---: | ---: |
| R2 plus boot | 8.51° | 4.26° | 0.31 s of 0.75 s | 25.3° on 0.53 s |
| Pitch/heave | 2.2° | 14.2° | 0.75 s, 4.7° | 12.0° on 1.05 s |
| Coupled three-axis | 0.5° | 2.3° | 0.75 s, 6.0° | 4.6° on 1.05 s |
| Free rider | 2.1° on 0.31 s | 2.2° on 0.25 s | 0.28 s of 0.75 s | 1.1° on 0.26 s |
| Coupled with rider pads | 1.1° | 5.5° | 0.75 s, 3.3° | 6.9° on 1.05 s |

Errors on failed rows use the common accepted prefix. The coupled model also completed the negative steering pulse with about 2.2° maximum error and improved the historical powered-slide response. Explicit load-sensitive bracing improves the independent boot-loaded case, while the added free rider motion shortens several runs when the anatomical support is removed. Keep the compact three-axis plant with existing reduced bracing as the coherent development candidate. Keep the pad model as a diagnostic and R2 plus boot as a reduced baseline. The existing study defaults are unchanged. [Matched 5, 10 and 20 ms telemetry](../../../data/experiments/speedway239/handling)

The frozen full-Drive launch exposes an unresolved vertical-policy mismatch. At 10 ms, pitch/heave stopped at **0.60 s** and the three-axis plant at **0.44 s** under the same 0.18 s front-support rule. The last respective front gaps were **+7.3 and +11.0 mm** with the rear still compressed. These are geometric wheel lifts, with some difference in timing and support balance. Exact C continued through a wheel-lift interval, with a peak front gap of **68.4 mm**, so a front-air timer alone fails to classify landing viability across the models. The rule remains in force. Dynamic launch moderated Drive while retaining the front-support check. [Exact and reduced launch traces](../../../data/experiments/speedway239/handling/handling-standing-full-launch.json.gz)

## Equilibria and stability

A damped numerical solve fitted roll, pitch, height, chassis heading relative to travel, steering, Drive, wheel and engine speed, three rider coordinates and foot extension. It used the real force and momentum equations. The point-mass lean formula served only as an initial guess. We tested 40, 50, 60, 70, 80 and 90 km/h at 25, 30, 34, 35, 40, 45, 52 and 70 m. Open-loop local qualification required the initial weighted residual to be below 0.35 and two seconds with positive swept hard-part margin, speed error at most 0.6 m/s, curvature error at most 0.003 m⁻¹ and roll drift at most 0.07 rad. Feedback qualification used six seconds, with final-three-second limits of 0.65 m/s speed error, 0.004 m⁻¹ curvature error, 1.5 m radial error and 0.24 rad/s roll rate.

| Plant | Open-loop trim passes / 48 | Feedback holds / 48 | Disturbed cases recovered under feedback |
| --- | ---: | ---: | ---: |
| R2 plus boot | 0 | 35 | 243 / 245 |
| Pitch/heave | 19 | 13 | 79 / 133 |
| Coupled three-axis | 31 | 14 | 90 / 217 |
| Free rider | 0 | 8 | 45 / 56 |
| Coupled with rider pads | 9 | 12 | 51 / 133 |

Three-axis open-loop trims reached **50 km/h at 25 m**, **60 at 30 m**, **70 at 35 m**, **80 at 40 and 45 m**, and **90 at 52 and 70 m**. The longest feedback outcomes also include marks at 0.5, 1, 2, 3 and 5 s. The separate perturbations apply 2° roll, 0.15 rad/s roll rate, 1° steering, 0.08 rad/s yaw rate, 0.10 Drive, 20 mm rider shift or 4% rear spin. None of the nominal or disturbed open-loop cases met the full six-second hold gate. The quoted open-loop speeds are two-second equilibrium witnesses. Recovery counts compare different qualifying sets and apply to the specific delayed controller. The initialized local circles remain mechanical evidence. All venue runs start from a legal stationary state or a state reached by exact C. [Equilibrium seeds, residuals, support probes and disturbance results](../../../data/experiments/speedway239/equilibria)

## Dynamic Drive and offline recourse

The causal controller estimates curvature using the projected road frame and samples steer and Drive commands on the same plant after accounting for the 50 ms activation delay. Each 60 ms decision scores roll response, predicted hard-part reserve, longitudinal acceleration, rear slip and steering change. It uses curvature to set a soft speed objective. It can reduce power during preparation and reapply it during recovery. The offline sweep varies lean response, preview, speed preference, line, posture and boot command across candidates.

On the standing three-axis root, **9/14** feedback settings completed. On the rolling three-axis root, **5/14** completed. The four fixed-Drive values 0.28, 0.48, 0.72 and 1.00 all failed from each matched root. They also failed when held only from 9 m before entry onward after following the same dynamically driven approach. The nominal standing three-axis run used applied Drive between 0 and 0.75. Its median absolute chassis-to-travel angle was **2.49°**, with a median rear slip angle of **3.37°** and maximum absolute bend roll of **38.3°**. The result demonstrates moderate-speed cornering and recovery with natural slip. [Standing and rolling summaries, failed controls and issued tapes](../../../data/experiments/speedway239/bend)

Offline slide experiments used seven control knots plus a suffix search from multiple viable parents. Each root had 60 initial histories and 45 distinguishable suffix proposals from five parents. The replay verifies the prefix through the next immutable activation. Ranking includes terminal roll and roll rate, inward travel, signed turn, sampled slide coverage and delayed lateral reserve. Drive, steer, rider and boot requests can all change in the suffix.

| Matched root | Longest acceptance fixed / varying | Powered inward slide coverage fixed / varying |
| --- | ---: | ---: |
| Historical slide | 1.09 / 1.34 s | 0.93 / 1.02 s |
| Slide initiation | 1.39 / 1.73 s | 0.69 / 0.75 s |
| Held curve | 1.14 / 1.48 s | 0.81 / 1.12 s |
| Held boot load | 0.91 / 1.79 s | 0.75 / 1.16 s |

These columns compare separate maxima. The coverage is the sum of qualifying powered inward samples. All offline histories stopped before the 2.4 s horizon. This remains a separate problem from the moderate-speed autonomous corner. [Offline trials and replay receipts](../../../data/experiments/speedway239/knots)

## Sporting gates

Geometric entry and exit come from the physical track topology projected at the reached start. Timing interpolates on station crossings. The recovery gate ends 22 m after exit. The start plus full-circuit clocks are distinct from the final eighth recovery marker. The same plant and causal policy run continuously across the circuit.

| Three-axis result at 10 ms | Time | Entry | Bend minimum | Exit | Exit +22 m | Boundary / hard part |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Standing, selected policy | 15.997 s | 60.10 | 59.52 | 59.52 | 63.96 | 2.862 / 0.102 m |
| Rolling reached C state | 13.959 s | 60.12 | 59.53 | 59.54 | 63.96 | 1.804 / 0.055 m |
| Standing, 60 km/h progression | 15.760 s | 59.66 | 59.00 | 59.84 | 66.14 | 3.726 / 0.090 m |

Speeds are in km/h. The progressive 45, 50 and 60 km/h limits passed. All four 70 km/h candidates failed, leaving 80 and 90 km/h as local mechanical evidence only. The R2 control reached higher speed on one complete bend at the cost of a weaker mechanical scorecard. The three-axis policy achieved **24.023 s** to the first full circuit, **87.339 s** to the fourth and **89.860 s** to the eighth recovery at 10 ms. At 5 and 20 ms it completed the fourth in **87.301 s** and **87.232 s**, respectively. The rolling three-axis and standing R2 runs also completed four circuits plus all recoveries at each mesh. These are reduced-model solo results. Native Box2D autonomy and multi-rider racing require independent qualification. [Staged speeds](../../../data/experiments/speedway239/bands) · [Circuit receipts and full telemetry](../../../data/experiments/speedway239/progress)

## Verification and reproduction

Release restore and build succeeded. The matched model regression returned 81 passes and the same ten expected Box2D guard rejections, with every parent test outcome and failure reason matching. The matched native-control selection passed 27/27. The repository-wide local run encountered historical fixtures omitted from the sparse checkout. The hosted workflow triggers on main pushes and pull requests, with a separate manual trigger. The experiment branch status is available at the Actions link below.

Build `tools/speedway-h26/H26.csproj` in Release. Use `dotnet H26.dll corner-239 . <output>` followed by `references`, `audit`, `handling`, `equilibria`, `knots` or `bend standing coupled-three-axis 14`. Use `bands <bend-archive>`, `progress <bend-archive>` or `replay <archive>` for the staged gates and standalone replay. The accepted states, command receipts and both minimum clearances are deterministic within each integration mesh. Exact nominal, Settled-27, D-54 and the other frozen exact reference digests and swept minima match. The four matched archived controls also retain independent shared-vs-separate geometry equality. Use `python tools/speedway-h26/results239.py data/experiments/speedway239` to validate the evidence manifest. [Model regression receipts](../../../data/experiments/speedway239/regression) · [Core simulation CI on the experiment branch](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-239)
