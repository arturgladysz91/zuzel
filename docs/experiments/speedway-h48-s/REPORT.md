# Study #229 H48-S · Slide initiation, energy dissipation and repeatable pace

**Stock spatial MODEL. Base `497b42c93033a77ca5cfd5f7a6e5f8c45bb23f07`.** The simulation retains the H25 default, stock engine and tyre laws, original rider and contact limits, the canonical clock and physical 50 ms command activation. Local qualification requires accepted motion through the full bend and 22 m, at least 0.50 m of swept boundary clearance and strictly positive swept hard-part clearance.

## Findings

1. **Why slow coast?** An active zero Drive request produces zero combustion work and negative net engine torque. The crank and rear wheel still carry enough energy to maintain positive rear contact slip and forward force during the first part of the coast.
2. **Can a powered slide slow the bike?** Yes at partial Drive. Recovery-01 slowed for a net 2.55 s with active Drive at or above 15%, mean tangential acceleration −0.54 m/s² and mean inward acceleration +10.34 m/s². The powered approach screens still gained speed at high and full Drive.
3. **Can acceleration extend farther?** The tested higher Drive floors held acceleration later and raised approach peaks. All 60 first-straight floor changes and all 60 small changes around the recorded approach stopped before full recovery. These tests establish the costs of later Drive release for the inspected lines and controllers.
4. **Is Recovery-21 better downstream?** With the exact 22 m checkpoints carried forward, the common continuation took 21.667 s via Recovery-21 and 21.480 s via Recovery-01. With the next straight and recovery reoptimized from each exit, the best observed time via Recovery-21 beat the best via Recovery-01 from the same original apex. The higher second exit speed is an opportunity contingent on the continuation.
5. **Two consecutive straights above 100 km/h.** Yes in the local stock MODEL. The fastest complete two-straight run recorded 100.99 and 102.07 km/h in 20.786547 s from the original apex through the third bend and final exit +22 m.
6. **Highest qualified speed.** The highest stock straight with its following bend and recovery complete was 102.49 km/h on the second straight. Its full matched horizon took 20.833769 s. All higher speed results remained diagnostic, including the reproduced 130.84 km/h straight-only control.
7. **Autonomous four-lap repetition.** Both new faster periodic candidates stopped in the second bend. The original refine-10 rolling baseline completed nominally. Its frozen rerun completed two of four new independent rolling starts, and its local high-speed maneuver remains outside the four-lap qualification envelope.
8. **Nature of the limits.** The mechanical candidates encountered low front load, roll momentum, chassis clearance and finite lateral force. The live controller also exhausted candidates on forecasts well upstream of many physical stops. The fixed-coast probes retained the same outcomes when the integration step was quartered. The tyre and engine-drag magnitudes still need surface- and engine-specific validation.

## Reproduced controls

All 14 listed references were propagated using their original physical seeds, active commands, pending queue, review clock and accepted schedule. All reproduced their accepted schedules, complete-state digests and dynamic digests. The 12.578 s comparator is `linked-41` and shares the original apex root with all four Recovery runs. `turn-120-08` reached beyond the exit but stopped before its 22 m recovery endpoint. Refine-10, the four old holdouts, both failed periodic transfers and the 130.84 km/h straight diagnostic reproduced their outcomes. [Reference receipts and actual profiles](../../../data/experiments/speedway229/references)

| Matched history | First straight peak (km/h) | Following exit (km/h) | Elapsed through exit +22 m (s) |
| --- | ---: | ---: | ---: |
| Linked-41 | 94.57 | 87.93 | 12.578 |
| Recovery-01 | 100.99 | 85.79 | 12.317 |
| Recovery-21 | 100.99 | 87.52 | 12.375 |

## Shaft, tyre and contact work

At the 100.36 km/h reached review, the inherited full-Drive command remained active for the first 50 ms. A subsequent zero-Drive sample had rear contact slip of +5.13 m/s, rear relative spin of 101.1 rad/s, net engine torque of −6.48 N·m, clutch torque of +13.56 N·m and rear contact longitudinal force of +1,055 N. The clutch subsequently reversed to −1.30 N·m while rear force was still +102 N. Rear force became negative only after slip crossed zero. Once the crank slowed relative to the geared rear wheel, the engaged clutch transmitted braking torque back through the driveline.

During the first 250 ms of active zero Drive, translation gained 89 J while crank and rear rotor kinetic energy fell by 1.186 and 1.633 kJ. Propagated translation initially gained speed even though the mechanical system lost 2.744 kJ. Across the accepted 0.508 s after activation, the run ultimately lost 1.923 kJ of horizontal translational energy and averaged −0.92 m/s². The 0.9 s request ended early on a directly propagated chassis-ground refusal with a negative left-peg height in the rejected state. That candidate state remained unaccepted. [A-hold work ledger, actual force, and shaft time series](../../../data/experiments/speedway229/screen/straight-100-A-hold.measurements.json.gz)

The engine-drag law models speed-proportional mechanical friction and a closed-throttle pumping term proportional to `(1 − Drive)² × crank angular speed`. At zero Drive the sum is `0.008 × crank rad/s` N·m, or approximately 6.4 N·m at 800 rad/s. The plant reconstructs gross combustion torque from the net full-throttle map and subtracts mechanical and pumping losses. The direction of the losses and their dependence on speed and throttle are physically plausible. The constants are provisional and a motored speedway-engine curve at the relevant throttle, RPM and temperature remains unavailable in this study. `40 + 0.20v²` is the stock provisional resistance force before low-speed regularization. The energy export labels the constant and quadratic shares separately. [Loss hypothesis](../../../tools/shared-world-speedway/H26Parameters.cs) · [Stock spatial force law](../../../tools/speedway-h26/UnifiedModel215.cs) · [Experimental analysis of four-stroke SI engine friction](https://doi.org/10.4271/900223)

### Powered sliding over the bend

For Recovery-01 the 2.554 s interval averages −0.537 m/s² tangentially and +10.343 m/s² inward. Each accepted step has at least 15% Drive, inward force and at least 0.10 rad of absolute vehicle sideslip. Net speed fell 4.93 km/h even with intermittent positive tangential acceleration. Recovery-21 gave 2.261 s at −0.506 and +10.301 m/s² under the same criteria. At 35% Drive the longest continuously slowing inward-slide interval shared by the two references is 80 ms. Neither reference yielded a net 0.25 m/s speed drop in a sustained inward-slide interval at or above 35% Drive. [Full-maneuver energy data and interval criteria](../../../data/experiments/speedway229/audit/whole-maneuver-energy.json)

| Accepted work or energy (kJ) | Recovery-01 partial-Drive interval | Recovery-01 whole following bend |
| --- | ---: | ---: |
| Gross combustion work | +21.11 | +64.09 |
| Front slip loss | 3.68 | 8.96 |
| Rear lateral slip loss | 6.23 | 13.43 |
| Rear longitudinal slip loss | 1.61 | 8.66 |
| Engine drag loss | 3.94 | 10.67 |
| Quadratic resistance loss | 3.93 | 11.40 |
| Constant resistance loss | 2.02 | See ledger |
| Boot contact dissipation | 2.55 | See ledger |
| Clutch, transmission and bearing losses | 1.28 | See ledger |
| Horizontal translational energy change | −3.97 | See ledger |
| Total stored mechanical energy change | −4.13 | See ledger |

The signed boot contact work over the full Recovery-01 horizon is −4.51 kJ. The ledger also carries steering and rider actuator work, suspension and pad losses, rotor energies and the accepted-step energy residual. The full-run energy closure error is 0.000076 J and the maximum linear impulse discrepancy is below 10⁻¹² N·s. The stock tyre law has a load-scaled combined-slip bound and the energy accounting closes. Shale shear, transient tread or surface effects and measured powered-slip forces could change the size of the reachable envelope. The present controlled comparison established a trajectory/authority limit within the stock law. It provided insufficient evidence to identify a specific alternative law and justify new coefficients. [Mechanical ledgers and power samples](../../../data/experiments/speedway229/audit)

## Reached entry states and longer Drive release

Each of the six approach groups starts from the same command-only continuation within that group. The starts are at 94.49, 100.36, 104.66, 110.23, 115.46 and 120.37 km/h. The 60 proposals compare coast with held or neutral steering, gradual preparation while coasting, and partial, high and full Drive with two graduated countersteer and turn-in schedules. The physical checks apply throughout the 0.90–1.26 s requested exposures. The experiment measures net tangential acceleration separately from the leftward normal component of the net horizontal force in the velocity frame. [Reached starts, manoeuvres and accepted work](../../../data/experiments/speedway229/screen/screen.json)

| Approach test | Complete exposure | Median tangential acceleration (m/s²) | Median inward acceleration (m/s²) |
| --- | ---: | ---: | ---: |
| A · Straight coast | 1 / 12 | −1.31 | +2.63 |
| B · Progressive steer and coast | 0 / 12 | −1.11 | +1.34 |
| C · Partial Drive | 0 / 12 | +0.94 | +2.15 |
| D · High Drive | 2 / 12 | +3.60 | +1.30 |
| E · Full Drive | 8 / 12 | +5.26 | +1.48 |

The medians include truncated exposures. All 10 high- or full-Drive exposures that lasted the requested window accelerated over their active interval. The screen ended 48 other proposals with a directly propagated chassis-ground refusal and one on the sideslip envelope. The measured state envelope retains velocity direction, track and hard-part margin, front and rear load, actual force vectors and utilization, projected yaw and roll moments, rear slip, roll rate, internal rider momentum and queued commands. At 100.36 km/h and 144 N front load the immediate projected inward curvature was 0.00318 m⁻¹, against 0.00156 m⁻¹ actual. The projected maximum freezes rear force and approximates front steering authority. Accepted curvature exceeded that projection in 10 of 60 probes during the first 0.20 s after activation. That comparison limits the projection to an instantaneous capacity estimate. Canonically propagated trajectories give the sampled reachable set as load and roll evolve, and a failed command in this finite set does not establish a mechanical speed ceiling. Moving from 2.5 ms to 1.25 ms and 0.625 ms retained all six straight coast terminal classes. The largest stock-to-finest difference was 0.055 m in last accepted station and 0.016 km/h in final speed. [State envelope and full rejection records](../../../data/experiments/speedway229/screen) · [Projection against accepted curvature](../../../data/experiments/speedway229/screen/entry-validation.json) · [Mesh convergence and impulse/energy checks](../../../data/experiments/speedway229/screen/convergence.json)

The first-straight screen requested Drive floors through +20, +30, +40 and +50 m while allowing the live steering and posture controller to prepare. The highest peaks by release point were 107.12, 115.19, 121.33 and 126.81 km/h. Of the 60 attempts, 57 stopped on controller forecasts and three on directly propagated limits. The largest peak ended on a hard-part forecast. A second 60-proposal screen retained the original recorded steering and posture choreography closely, with small Drive increases and steering trims prescribed only while mechanically eligible. Its furthest run reached 505.80 m and then received a direct swept-boundary refusal. Retiming Drive alone without adapting the ensuing motion was enough to lose the original recovery. [Live preparation screen](../../../data/experiments/speedway229/preparation/linked.json) · [Matched trim screen](../../../data/experiments/speedway229/refine/refinements.json)

## From one recovery to the next

The zero-override controls carry the full accepted Recovery-01 and Recovery-21 states through their original exit +22 m endpoints before continuing at the next review. The optimized branches fork at a reached review before the second straight and preserve the original apex root, all accepted prefix motion, active command and FIFO. The following-bend selector waits for a loaded front, bounded roll rate and bounded wheelspin before adopting a recovery reference. The long-horizon clock runs through the third bend and final exit +22 m.

| Complete branch | Total (s) | First peak (km/h) | Second peak (km/h) |
| --- | ---: | ---: | ---: |
| Recovery-01, exact checkpoint then common continuation | 21.480 | 100.99 | 89.70 |
| Recovery-21, exact checkpoint then common continuation | 21.667 | 100.99 | 88.56 |
| Recovery-01, optimized second straight | 21.040 | 100.99 | 95.62 |
| Recovery-21, fastest complete initial follow-up | 20.872 | 100.99 | 98.23 |
| Recovery-21, fastest second straight in follow-up | 20.876 | 100.99 | 99.42 |
| Recovery-21, fastest complete two-straight horizon (`limit-17-855`) | **20.787** | 100.99 | **102.07** |
| Recovery-21, highest complete second straight (`limit-17-875`) | 20.834 | 100.99 | **102.49** |

The paired screen completed 6/64, and the focused Recovery-21 follow-up completed 16/60. The final near-threshold screen completed 13/50, including six proposals with both peaks above 100 km/h. Those six represent three distinct accepted trajectories because the +17 m and +18 m request cutoffs fell on the same review. The fastest witness retained 1.044 m swept boundary clearance and 3.61 mm swept hard-part clearance across the complete horizon. The highest-speed witness retained 1.041 m and 4.84 mm. All ranking comparisons use the same original apex state. The search trials branch from reached exit states downstream of one approach. They provide no independent initial-condition robustness claim. [Paired continuations](../../../data/experiments/speedway229/extension) · [Recovery-21 follow-up](../../../data/experiments/speedway229/followup) · [Near-threshold screen](../../../data/experiments/speedway229/limit/linked.json) · [Independent replay and full accepted mechanical states](../../../data/experiments/speedway229/replay)

![Actual XY trajectories, speed and active Drive](../../../data/experiments/speedway229/trajectories.png)

## Periodic transfer and runtime

On the prior paired reserve paths, the transferred and successful local states at the sampled station near 492 m were still similar in speed, front load and roll rate. Near 506 m the transferred state had 473.8 N front load, +3.60 rad/s roll rate and −0.036 rad heading error, versus 670.4 N, +0.03 rad/s and −0.127 rad in the successful local path. This brackets the major loss of recoverability to about 492–506 m on that comparison. Earlier handling already differed modestly on the straight. The pair probes reproduced by #228 show that both late policies reach the endpoint from the local state and both refuse from the transferred state. The new nominal guards act earlier, over 34–41 m of lookahead, and request roll damping and reduced Drive when front loading or roll rate crosses the gate. They stopped at 516.23 m and 514.91 m on hard-part forecasts. [Replayed transfer profiles](../../../data/experiments/speedway229/autonomy/divergence.json.gz) · [Paired checkpoint evidence](../../../data/experiments/speedway228/transfer-matched.json.gz) · [New nominal candidates](../../../data/experiments/speedway229/autonomy/nominal.json)

With both candidates short of the nominal finish, the selection froze refine-10 before opening four independently balanced 40 km/h-class rolling starts with empty command queues. A and C completed flying four laps plus 22 m, with lap-window times of 71.57 and 71.50 s. B and D stopped at 510.73 and 511.58 m, on roll and hard-part forecasts respectively. The earlier #228 four holdouts reproduced their separate 2/4 result. [Freeze](../../../data/experiments/speedway229/autonomy/freeze.json) · [Fresh starts and results](../../../data/experiments/speedway229/autonomy/held.json)

The dedicated single-worker rerun executed all 1,272 reviews to the four-lap +22 m endpoint and matched the refine-10 motion digest. The current host was below the 60 CPU-second ceiling and FAST50 still failed. Fresh-run and candidate timing receipts were measured during the parallel study. Physical activation stays at 50 ms independently of all computational timings. [Study #229 benchmark](../../../data/experiments/speedway229/runtime/runtime.json) · [Study #228 benchmark](../../../data/experiments/speedway228/runtime.json)

| Dedicated refine-10 timing | P50 (ms) | P95 (ms) | P99 (ms) | Max (ms) | Missed 50 ms | Controller CPU (s) | Plant CPU (s) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| #229 host | 13.191 | 51.208 | 64.330 | 252.767 | 68 / 1,272 | 25.078 | 25.406 |
| #228 host | 23.890 | 95.528 | 120.370 | 257.972 | 291 / 1,272 | 45.531 | 285.359 |

Legacy standing-start and native S gates remain separate. This run used rolling spatial MODEL qualification and zero native Box2D worlds. No standing-start 60 s or native S3 result was earned.

## Reproduction and publication

Use the exact base and build `tools/speedway-h26/H26.csproj` on .NET 8. From the repository root set `SPEEDWAY_BOX2D_NO_WORLDS=1`. For each stage write to a fresh directory. The study entry is `dotnet <build>/H26.dll slide-229 . <output> <stage>`. Use `references`, `screen`, `audit`, `linked`, `refine`, `linked extension`, `linked extension followup`, `linked extension followup limit`, `autonomy nominal`, `autonomy held` and `autonomy divergence`. Share the autonomy output directory between nominal and held so the latter reads the frozen policy. `verify [--states] <archive> ...` independently integrates the issued commands without feeding the accepted schedule to the plant. `plot229.py` renders the measured traces and `verify229.py` checks the evidence coverage and the SHA-256 manifest. [Experiment data](../../../data/experiments/speedway229) · [Driver](../../../tools/speedway-h26/Slide229.cs) · [Evidence verifier](../../../tools/speedway-h26/verify229.py)

The solution built with zero warnings and errors. The matched 64-test selection had 54 passes and the same ten guarded native-world failures as #228. The supplemental spatial and canonical selection passed 13/13. The existing hosted workflow triggers on `main` pushes or pull requests. The study publishes to `experiment/speedway-229` as an experiment branch. [Local regression receipts](../../../data/experiments/speedway229/regression) · [Hosted CI triggers](../../../.github/workflows/ci.yml)
