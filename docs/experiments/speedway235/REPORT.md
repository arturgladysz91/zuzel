# Study #235 H54-F — Front-wheel authority, rider load transfer and high-speed corner entry

The Drive increase caused most of the front unloading at the historical fork. A forward target requested at that review had little immediate effect. Starting rider motion in the preceding bend raised front load and steering reserve at high Drive, but none of the new runs combined a peak above 105 km/h with the full next bend and exit plus 22 m. The quickest new run from the matched early root took 12.165 s versus 11.854 s for refine-10. Exact C and refine-10 remain the experimental baseline.

This is a MODEL study from `80108523ee384049494b556844d47e9a9d6b029d`. The 147 kg system uses the existing B drivetrain, exact C geometry and force evaluation, 2.5 ms nominal accepted steps, a 50 ms command delay, and the same limited rider and unilateral contacts. The experiment adds opt-in telemetry and offline interventions. H25 remains the default. Native Box2D remains gated for the model tests. [Evidence index](../../../data/experiments/speedway235/README.md) · [Measured trajectories and profiles](../../../data/experiments/speedway235/authority.png)

## Historical fork and activated controls

B-100-0 and recourse-00, -03, -04 and -53 reproduced the archived accepted schedule, states, dynamics and endpoint bitwise, including swept minima. Their last identical causal root is at 29.233833939820798 s and 429.6783841879459 m, 48.4897 m before geometric entry. The active command at the review was already full Drive and −0.013423224 rad steer, with a forward target of +0.0237958 m. The pending FIFO was empty immediately before the new request. The new command became active at 29.283833939820800 s, exactly 50 ms later. The complete mechanical state, preceding midpoint forces, FIFO and newly activated state are recorded together.

| Path | New Drive | New steering (rad) | Forward target (m) | Lateral target (m) | Vertical target (m) |
| --- | ---: | ---: | ---: | ---: | ---: |
| B-100-0 | 0.032098 | +0.02254963 | +0.067654 | −0.003499 | −0.019436 |
| Four fast witnesses | 1.000000 | +0.00787068 | +0.023796 | +0.003240 | −0.007436 |

At matched stations around 433 m the two paths had 636.75 N and 147.94 N front load, 343 N and 1,187 N rear longitudinal force, and 0.068 and 0.257 rear longitudinal slip. Their measured roll rates were +0.181 and −0.070 rad/s. Near 447.7 m the 115-band witness carried 131.44 N at 114.02 km/h, with 1,101 N rear longitudinal force, 276 N lateral force, +0.00204 m⁻¹ velocity curvature and −0.877 rad/s roll rate. A nearby B-100-0 sample carried 743.25 N at 98.20 km/h. The approximate review values in #234 and these midpoint-force samples come from the same immutable motion at slightly different accepted stations. [Exact fork and activation receipts](../../../data/experiments/speedway235/causal/fork.json) · [Historical command tapes and load, roll and slip profiles](../../../data/experiments/speedway235/causal/controls)

## Pitch and load-transfer balance

The nominal static contact forces were 662.72 N front and 779.48 N rear. The loaded static COM height was 0.542 m over a 1.300 m projected wheelbase, about 0.597 m ahead of the rear contact and 0.703 m behind the front. During motion the audit reconstructs those lever arms from the actual pitch, roll, contact and rider state. The first-order acceleration contribution uses `−m aₓ h/L` with yaw-axis longitudinal acceleration, actual height and projected wheelbase. The balance separately accounts for vertical acceleration, contact-height differences, drag acting through the COM, foot force and moment, and the change in total pitch-axis angular momentum. The contact gap and normal response capture the compliant vertical dynamics of exact C. This baseline has no independent suspension-travel state.

| Front-load terms (N) | B-100-0 at 432.99 m | Fast at 433.13 m | Fast at 447.70 m |
| --- | ---: | ---: | ---: |
| Weight and actual contact lever arms | 659.15 | 656.26 | 651.62 |
| Acceleration transfer | −57.73 | −405.53 | −344.37 |
| Vertical acceleration | −20.71 | −3.01 | −70.03 |
| Contact-height correction | −0.06 | −3.47 | −2.89 |
| Drag contribution | −82.97 | −84.21 | −96.26 |
| Foot contribution | 0.00 | 0.00 | 0.00 |
| Transient pitch momentum | +139.06 | −12.09 | −6.62 |
| **Measured front normal** | **636.75** | **147.94** | **131.44** |
| Measured rear normal | 760.02 | 1,287.51 | 1,155.64 |
| Actual along-path acceleration (m/s²) | 0.94 | 6.68 | 5.84 |

About 348 N of the 489 N front-load difference at the first spatial match comes from the acceleration term. The transient pitch contribution changes by about 151 N, largely because the recovering reference temporarily transfers support back onto the front. The higher-speed 131 N sample has a small transient pitch term, with acceleration, drag and downward COM acceleration providing most of the reduction. The equations use the same moment-arm dependence as the standard quasi-static motorcycle relation. That supports the scale of the model prediction. No measured speedway fork-load trace was available for independent calibration. [Motorcycle longitudinal force relation, Eq. 17](https://arxiv.org/pdf/2503.23984) · [Model balance and pitch traces](../../../data/experiments/speedway235/causal/controls)

The audit closes the total angular impulse against the accepted change in momentum about the fixed fork pitch axis. In the first 0.25 s the measured changes were −17.00 N·m·s in B-100-0 and −11.85 N·m·s in the 105-band witness, with respective front normal impulses of 132.20 and 67.59 N·s. Both had the same impulse through activation. The archive reports tyre and foot moment, support pad forces, internal rider actuator force and power, pitch rate and angular acceleration, and frame/link, rider and rotor angular momenta. At the early spatial match the rear rotor was losing 105.30 N·m of spin torque in the reference and gaining 12.99 N·m in the fast approach. The frame responds to the relative-motion and rotor momentum changes through the coupled solve. Adding these internal torques a second time to the total external balance would duplicate them. The instantaneous closure is a consistency check on exact C. It does not independently validate the tyre law or the real track setup. [Integrated and instantaneous receipts](../../../data/experiments/speedway235/causal/controls)

## Matched intervention and steering authority

The eight-way comparison starts at the same fork, keeps lateral and vertical targets and foot request at the fast values, and independently switches Drive, steering and forward target between historical levels. The original complete B control and a single-request intervention with all historical axes provide separate context. Each short intervention holds the request and runs against the original FIFO. The following effects are high-setting minus low-setting averages, time-weighted after activation within the first quarter-second from request.

| Effect | Front load (N) | Inward lateral reserve (N) | Actual front yaw moment (N·m) | Actual front roll moment (N·m) |
| --- | ---: | ---: | ---: | ---: |
| Drive, 0.0321 → 1 | −463.91 | −644.38 | −70.64 | −28.77 |
| Steering, +0.00787 → +0.02255 rad | +5.52 | −43.40 | +36.82 | +31.55 |
| Forward target, +0.02380 → +0.06765 m | +0.56 | +0.79 | −0.17 | +0.05 |

At 0.50 s the Drive effect was −441.75 N front load and the forward effect +3.78 N. Steering had a −73.12 N load effect at that horizon, alongside positive effects on actual front yaw and roll moments. The motion and contact histories have diverged by then. Larger actual moment consumes some lateral force reserve. A larger front normal load alone therefore does not predict the response to an additional steering request. Under full Drive the higher historical forward request moved the rider only about 2 mm in the high-Drive, lower-steering cell over the full 0.50 s. The simulation treats the target as an actuator request, with the original 700 N and 350 W limits and internal momentum exchange. [All eight cells, full-axis check and accepted steps](../../../data/experiments/speedway235/causal/factorial) · [Main and interaction effects](../../../data/experiments/speedway235/analysis.json)

Sixty intermediate requests varied steering across a small legal range, the forward target up toward 0.22 m, and five Drive levels. Mean front load across the 12 trials at each level over the available 0.50 s decreased from approximately 430, 317, 231 and 181 N to 148 N at Drive 0.25, 0.50, 0.75, 0.90 and 1. All 12 full-Drive trajectories accepted 0.50 s. Three 0.25-Drive trajectories stopped early, so the first group includes shorter intervals. This is a joint diagnostic sweep. The controlled eight-way design provides the causal comparison. [Intermediate requests, applied posture and force traces](../../../data/experiments/speedway235/causal/intermediate)

Inward reserve is the remaining positive front lateral force within the instantaneous combined-force capacity at the current longitudinal force. The archive also includes the model's directional yaw and roll moment bands, actual wheel moments, steering rate saturation, slip angle, rear slip, roll and roll momentum, yaw relative to velocity, and signed velocity-path curvature. The moment bands describe local available reactions. The paired ±0.006 rad interventions measure actual response with the full coupled plant.

| Nominal band (km/h) | Actual speed (km/h) | Distance left to entry (m) | Front load at root (N) | Inward ≥0.01 rad by 0.25 s / 10 | Accepted to 0.50 s / 10 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 90 | 89.48 | 34.17 | 623 | 0 | 10 |
| 100 | 100.15 | 36.67 | 730 | 5 | 10 |
| 105 | 105.03 | 41.63 | 655 | 1 | 8 |
| 110 | 109.97 | 25.12 | 792 | 10 | 10 |
| 115 | 115.20 | 28.72 | 179 | 10 | 10 |
| 120 | 119.90 | 20.88 | 389 | 8 | 6 |

The roots differ in momenta, position, yaw, tyre slip, and remaining distance. They are physically reached samples for an envelope, with matching only inside each band. At 120 the ±0.006 rad steering comparisons changed final velocity direction by 0.0008–0.0027 rad over the quarter-second. The paired response was 0.0026–0.0039 rad at the 110 root except at full Drive, where it was 0.0017 rad. A positive change in velocity heading and a successful short rollout establish local response. The full-course results below determine recovery qualification. [Physically reached states and paired propagation](../../../data/experiments/speedway235/causal/envelope)

## Earlier rider movement

The matched early screen crossed five reached roots, requested Drive of 75%, 90% or 100% and four forward treatments. Four roots were taken from exact C at stations 386.84, 406.55, 415.90 and 430.74 m, spanning the preceding bend to the first 15 m of straight. The fifth used the matched B history at 426.39 m, two reviews before the fork. The target amendments only altered the forward axis in this paired screen. The separate posture and technique screens also varied lateral and vertical targets with roll preparation. Their effects are treated as coupled.

With a 100% request from 386.84 m, the untreated and +0.22 m forward arms averaged 0.955 and 0.956 activated Drive over their powered samples. Actual mean rider X went from +0.003 to +0.209 m against the same frame-relative coordinates. Mean front load increased from 180 to 296 N, lateral reserve from 266 to 445 N, and the front yaw moment band from 5.99 to 8.58 N·m. The measured fore–aft COM shift from that actual rider displacement corresponds to about 109 N of static lever-arm change. The larger intervention needed the time provided by the earlier root. Peak powered speeds were about 91.5 km/h in these two arms.

With preparation starting at 406.55 m the +0.22 m treatment raised full-request mean load from 159 to 197 N near similar powered peaks around 108 km/h. Starting at exit reduced the comparable gain to 13 N. At the 426.39 m B root the +0.068 m forward treatment added around 9 N and 6 N of reserve near the same powered peak of 118 km/h. The +0.22 m setting added only 3 N and lost roughly 4 N of reserve there. Earlier motion can preserve measurable steering authority. These results leave timing, roll reversal and bend completion as additional constraints. [Paired early treatments and achieved rider motion](../../../data/experiments/speedway235/early) · [Coupled posture and technique trials](../../../data/experiments/speedway235/sport)

## Complete maneuvers and outside corridor

The offline search applied A, strong acceleration then release, B, anticipatory posture with progressive countersteer, C, powered inward preparation, and D, coordinated partial-Drive sliding. Each review re-solved the inverse for the physically reached state. The continuation stage retuned acceleration, preparation and recovery around selected technique parents and attempted a second bend in 16 cases. The late-root searches used the original B tape to reach matched intervention states and then optimized branch control. Both the changed and neutral-regenerated branches were judged against the immutable B-100-0 replay. The regenerated trim control diverged and stopped at 582.78 m. It does not replace the independently reproduced B benchmark.

| Stage | Unique | Accepted to 2 s | Complete to exit +22 m | Highest observed peak (km/h) |
| --- | ---: | ---: | ---: | ---: |
| Coupled posture | 60 | 40 | 0 | 118.52 |
| Techniques A–D | 60 | 60 | 2 | 109.02 |
| Retuned continuation | 60 | 60 | 7 | 113.57 |
| Paired early posture | 60 | 26 | 0 | 118.86 |
| B-root recourse | 60 | 60 | 0 | 117.97 |
| B-root trim | 60 | 60 | 0 | 106.02 |

Every branch in the table passed the 0.25, 0.50 and 1 s milestones. Some stages deliberately stopped on a short clock and are excluded from claims about the following bend. The B-root recourse had 58 direct swept-boundary refusals, one forecast budget refusal and one forecast orientation refusal. Fifteen direct 0.25 s alternatives from forecast-refused roots in the two B searches also failed the strict continuation check. These late alternatives do not contradict the earlier #234 short-action discordance, measured from earlier states and on a shorter horizon. [Complete times, horizons and stop reasons](../../../data/experiments/speedway235/analysis.json) · [Sporting tapes](../../../data/experiments/speedway235/sport) · [B-root recourse](../../../data/experiments/speedway235/recourse) · [B-root trim](../../../data/experiments/speedway235/trim)

The quickest new matched completion was B-type continuation-00 at 12.165 s. It reached 89.60 km/h, entered at 80.16, reached a 63.44 minimum, and exited at 74.61 km/h. Its swept reserves were 2.678 m and 42.35 mm. The neutral exact C refine-10 restart from the same root completed in 11.854 s with an 89.48 km/h peak, 82.20 km/h entry and 74.61 km/h exit. Over its separately matched late-root window the historical B-100-0 remained the above-100 qualifier at 102.24 km/h, with an 88.35 km/h entry and 87.49 km/h exit in 9.318 s. Timing comparisons use identical starts. None of the linked candidates qualified through two complete fast straights. The highest new incomplete peak was 118.86 km/h in early-4-09. No stronger complete policy was available to transfer autonomously. [Matched early-root control](../../../data/experiments/speedway235/sport/matched-refine-10.json.gz) · [Continuation-00](../../../data/experiments/speedway235/sport/continuation/continuation-00.json.gz)

Powered inward preparation occurred in the model. C-type continuation-08 accumulated 18.97 m with activated Drive of at least 0.50, positive tangential speed change and inward acceleration of at least 0.90 m/s². Its main release was from 1.00 to 0.665 at station 462.95 m, at 110.94 km/h and 4.50 m static outer-footprint clearance. It stopped before geometric entry. The complete continuation-00 accumulated 5.95 m by the same definition. Its main release was from 0.419 to 0.187 at 441.70 m, 89.34 km/h, 59.77% of track width from the inside and 3.35 m static outer-footprint clearance.

The outside screen initiated the line change during the previous bend. The inherited diagnostic requires an actual outward offset, outer footprint within 1.55 m, at least 0.50 m swept outer clearance, low outward velocity and roll rate, positive actual tangential acceleration and a 175 N support diagnostic. That last value is a corridor reporting criterion only. It is not a universal qualification gate or plant constraint. The longest interval was 0 m in every stage. All accepted steps continued to use the full swept geometry and mandatory 0.50 m clearance. [Timing, release stations and corridor receipts](../../../data/experiments/speedway235/sport/continuation.json)

## Eight findings

1. **Is front-wheel unloading physically plausible?** Yes within exact C. The balance and the known lever arms account for the low loads, led by acceleration transfer. The 131 N estimate remains uncalibrated against physical speedway load measurements.
2. **Which input dominates?** Drive. The matched quarter-second change removed about 464 N of front load and 644 N of inward lateral reserve. Steering responded strongly in yaw and roll moments. Late forward motion had little immediate effect.
3. **Can earlier rider movement preserve steering authority?** Yes locally. Earlier forward motion improved reserve and the yaw moment band at almost identical high Drive. Gains diminished sharply when the first request moved toward the fork.
4. **Can acceleration and inward preparation overlap?** Yes. The model executed powered inward motion in both incomplete high-speed trials and a legally complete lower-speed maneuver.
5. **Is insufficient deceleration still the primary limitation?** The fork shows that useful front authority and preparation were lost before turn-in. Higher entry speeds still needed a workable release and translational heading change. The study does not identify a single required deceleration curve.
6. **Can improved authority enable stable outside acceleration?** It did not in the tested proposals. The experiment did not establish the requested 15–25 m corridor.
7. **Can a complete maneuver exceed 105 or 110 km/h?** Neither threshold qualified. The verified historical exact-C-compatible B benchmark remains 102.24 km/h. The highest new unqualified peak was 118.86 km/h.
8. **Is the remaining limitation mechanical, numerical or controller-related?** The observed front-authority loss is mechanical within the model. Both direct swept refusals and inverse forecast cutoffs constrain the tested search. The exact replay and force balance found no integration anomaly that explains the main load drop. The finite controls establish neither a global physical limit nor a need for a parameter correction.

## Reproduction, runtime and regression

Build `tools/speedway-h26/H26.csproj` in Release. Set `SPEEDWAY_BOX2D_NO_WORLDS=1`, then use `dotnet H26.dll authority-235 . <fresh-output> <stage>` with stages `causal`, `early`, `sport`, `recourse` and `trim`. Use a separate output directory per stage because archives are created exclusively. Run `learn-234 . <fresh-output> baseline` for the inherited 26-tape MODEL comparison. `results235.py` validates the packaged chronology, regime results, force closure, command-only receipts and file hashes. `plot235.py` regenerates the measured plots.

The Release driver built with zero warnings and errors. The model selection matched all 78 parent outcomes and messages, with 68 passes and the same ten Box2D construction guards. The 26 archived nominal, held and high-speed baseline replays matched bitwise. Concurrent offline timings are retained with each candidate. Continuation-00 recorded 1.94 controller CPU seconds and 2.13 integration CPU seconds over its local run, and two reviews above 50 ms out of 203. It provides no live FAST50 qualification. The existing CI file runs on main pushes and pull requests, with manual dispatch available. Publication targets only the experiment branch. No merge or pull request was created. [Local regression receipts](../../../data/experiments/speedway235/regression) · [Hosted CI configuration](../../../.github/workflows/ci.yml)
