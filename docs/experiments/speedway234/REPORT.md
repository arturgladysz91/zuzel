# Study #234 H53-L — Learned riding techniques and high-speed preparation

H53-L is a tools-only experiment from `ed18149c831f90b645840b0e8b015ca914114b61`. Exact C from #233 supplies the same B drivetrain, 2.5 ms nominal accepted clock, zero additional soil resistance and 50 ms command activation. The 33 ms `refine-10` inverse remains the comparator and recovery fallback. The reference Toruń statistics are 113.4 km/h median heat maximum, 14.82 s median flying-lap statistic and 61.335 s median standing-start heat. They describe the captured heats and do not enter the controller or plant equations. [Study #233 baseline](../speedway233/REPORT.md) · [Calibration samples](../../../data/experiments/speedway232/pge-context.json)

## Baseline and causal comparison

The replay campaign takes the C nominal tape, all 20 previously held starts, B-100-0 and four failed high-speed recourse cases. Each run starts from its archived physical state and regenerates accepted steps from issued commands. The physical digests cover the schedule, states, dynamics and endpoint. Swept minima are compared separately. The former holdouts serve as regression cases only.

The high-speed audit aligns measures to actual projected station and compares with B-100-0. It records full state and pending FIFO at review boundaries, translational direction relative to the road, yaw, projected roll momentum and rate, contact normal loads and force competition, rotor kinetic energy, actuator state and energy terms. Local alternatives launch from the same reached state and include natural coasting, early countersteer, opposite roll recovery, three powered combinations, and the available nominal inverse option. The 155 ms comparison tests two propagation paths from the same state and FIFO. The forecast uses the bounded medium interval; the direct run uses the canonical 2.5 ms clock and the strict footprint. A local certificate establishes a short executable action. A complete bend requires the later recovery marker and remains a separate result.

All 26 archived motions reproduced bitwise, including the swept boundary and hard-part minima. The four high-speed paths had the same complete root as B-100-0. Their first differing request was 29.234 s at about 429.68 m, 48.49 m before the next bend. B-100-0 requested 0.032 Drive and +0.02255 rad steer. The shared fast prefix requested full Drive and +0.00787 rad steer. By the 433.06 m fast review, front load had dropped to 147 N versus 636 N at the nearby witness review. Its rear slip was 0.257 versus 0.062. This split precedes the final roll refusals and identifies a coupled upstream control divergence, not an isolated throttle or steering effect. [First changed requests](../../../data/experiments/speedway234/causes/prefix-divergence.json) · [Baseline replays](../../../data/experiments/speedway234/baseline/baselines.json)

At 447.54 m, the shared 115–120 km/h prefix travelled at 113.94 km/h. The front supported 131 N and the rear produced about 1,101 N longitudinally and 274 N laterally. The nearby B-100-0 review carried 740 N on the front and was already shedding speed. Here the fast case was still generating little inward curvature, 0.0019 m⁻¹, and had −11.94 kg·m²/s of projected roll angular momentum compared with −4.34 for the witness. The 115 km/h case then reached −111.66 kg·m²/s and developed outward velocity curvature 11.48 m before the bend. The 120 km/h case decelerated after entry, but at the last review it was still at 107.94 km/h, with only 0.0097 m⁻¹ inward curvature against 0.0225 for the witness and about 0.18 rad of outward velocity error. The 105 case slowed into the bend, then lost both wheel contacts after excessive opposite roll rate. The four failures represent different points on the same initial acceleration–preparation problem.

| Sampling band | Peak at a review (km/h) | Last review speed (km/h) | Recorded stop | Directly viable short alternatives / forecast disagreements |
| ---: | ---: | ---: | --- | ---: |
| 105 | 105.03 | 74.19 | Roll forecast, orientation | 49 / 6 |
| 110 | 111.85 | 93.68 | Roll forecast, chassis-ground | 46 / 4 |
| 115 | 116.69 | 110.86 | Orientation | 35 / 7 |
| 120 | 121.27 | 107.94 | Pending continuation, chassis-ground | 49 / 6 |

Of 206 matched 155 ms alternatives, 179 verified in the unchanged direct plant. The bounded forecast verified 156 of those and missed 23, including 20 budget cutoffs and three swept-ground forecast differences. At each last review none of the sampled alternatives passed direct propagation. Earlier reviews still contained viable local actions. This establishes that the early opportunity was larger than the late inverse's refusal log suggests. It does not establish that any sampled short alternative leads to a complete high-speed bend. [Matched states and alternatives](../../../data/experiments/speedway234/causes) · [Measured causal profiles](../../../data/experiments/speedway234/causal-profiles.png)


## Offline technique library and online policies

Nominal C, B-100-0, B-22 and two independently prepared development starts are the development sources. A row is eligible only after its original command and FIFO pass a new 110 ms spatial rollout with whole-footprint clearance of at least 0.50 m and strictly positive hard-part clearance. The library stores state-relative descriptor vectors, the active and irrevocable pending commands, the proposed action and its local certificate. Nine technique labels describe the verified example's phase or mechanics. A label does not promote a local example to a race-qualified maneuver.

| Arm | Live decision |
| --- | --- |
| A | Original 33 ms physical inverse and `refine-10`. |
| B | Nearby examples in phase and mechanical state, interpolated when similar, with feedback on roll and roll rate. |
| C | The same local library with regularized local response slopes for steering, Drive and the three rider target axes. |

B and C calculate commands from current observations. Phase narrows the lookup, and actual speed, offset, velocity direction, roll, yaw, loads, wheelspin, rotor and rider state, steering and clearance determine similarity. The rolling controller predicts no required trajectory and sets no physical state. A proposal receives at most one bounded exact-geometry physical forecast per review. If the learned action is unfamiliar or fails, the inherited inverse can propose a new action subject to the same separate certificate. An empty set of verified actions ends the run. The accepted plant uses its unchanged authority and clock. The compact forecast queue drops consumed entries only, and a sampled parity check compares it against the same physical forecast made with the full history.

Per-thread allocation counters separate proposal construction, primary and fallback forecasts, optional inverse work and actual command-array append traffic. Accepted-step work is included in complete-run allocation. Managed collection counts come from the process runtime. Wall latency and a physical activation delay are different clocks.

The offline campaign took 93.08 wall seconds on the study host. It certified 2,927 examples and compiled 131 local fits. Forty-five otherwise reachable examples exceeded the 120-advance forecast budget. All 65 matched compact-versus-full-history forecast receipts were equal after normalizing the cursor of the consumed queue. Joint state feedback was fitted under regularization to avoid strong derivatives in sparsely sampled regions.

The original short approach label had zero high-speed preparations in the last 17 m before turn-in. That is itself consistent with the successful maneuver's early throttle reduction. An annotation review classified 36 already-certified 94–102.21 km/h preparation examples from B-100-0 and B-22, between 17 and 48 m before entry, where the proposed action requested low Drive or forward load transfer. It changed only technique labels, leaving every numeric byte, command and fitted coefficient intact. The pure B/C benchmark and the later guarded model therefore use the same numerical policy and differ in how they decide when to call it. [Library coverage and audit](../../../data/experiments/speedway234/train/library-summary.json) · [Earlier preparation examples](../../../data/experiments/speedway234/train/early-preparation.json)

### Standalone B and C

The gate verified the action that was about to become active, but the extrapolated path could lose future options over repeated actions. B followed its learned output through 74 reviews and stopped 15.02 m into track distance. C followed 70 and stopped at 11.56 m. The fresh independence screen on the farther-reaching B variant produced 0/20 completions. All nine matched skill runs of that variant also stopped early. Their shortened wall times cannot be compared to complete four-lap runs.

| Arm | Accepted end (m) | Repetitions | Wall range (s) | Misses per repetition |
| --- | ---: | ---: | ---: | --- |
| A | 1,297.12 | 1 | 35.04 | 7 of 1,283 reviews |
| B | 15.02 | 2 | 3.51–3.53 | 9 and 8 of 75 reviews |
| C | 11.56 | 2 | 3.26–3.40 | 5 and 6 of 71 reviews |

The initial forecast and data pipeline therefore establish a validated action library, with explicit domain failures under repeated closed-loop use. A short physical certificate does not guarantee recursive feasibility. The guarded H revision permits learned actions only within measured straight-line load, alignment, slip, lean and clearance reserves. It checks the terminal forecast state again before issuing the action. Its other states go directly to the existing inverse and its original accepted-plant checks. This avoids applying both a full learned forecast and a redundant inverse at predictably difficult positions. [Prototype runtime and decisions](../../../data/experiments/speedway234/benchmark) · [Prototype held and skill receipts](../../../data/experiments/speedway234/held)


### Guarded H nominal timing

All nominal timings used the Windows Ryzen 5 5600 and .NET 8.0.26. The H campaign runs A and both H repetitions on one worker in succession. Runtime excludes independent replay and serialization. A reproduced the parent C motion. H reproduced its own commands, schedule and accepted motion across both repetitions, and both reached four laps plus 22 m.

| Arm | Wall (s) | Controller CPU (s) | Plant CPU (s) | Allocated (GB) | P50 / P95 / P99 / max (ms) | FAST50 misses |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 35.88 | 19.38 | 16.19 | 26.49 | 9.43 / 32.97 / 47.14 / 75.08 | 4 / 1,283 |
| H repeat 1 | 35.51 | 19.03 | 16.23 | 26.67 | 8.70 / 32.45 / 47.61 / 115.18 | 3 / 1,284 |
| H repeat 2 | 35.56 | 19.64 | 15.80 | 26.67 | 8.92 / 32.93 / 46.61 / 56.61 | 3 / 1,284 |

The settled-straight guard chose the inverse before proposing a learned action at 1,234 reviews. Of the 50 reviews that attempted a learned action, nine passed the local physical forecast but did not meet the terminal reserve for H. The inverse issued a command at all nine. H used 41 learned actions and completed with minimum boundary/hard-part reserves of 1.742 m and 16.87 mm. A and H four-lap times were 72.1825 and 72.1850 s. Their nominal ordinary-straight peaks were 89.88 and 89.89 km/h. None reached the single-rider wall target of 25 s. In H, recorded allocation was about 19.35 GB for inherited inverse work, 0.87 GB for the learned-action physical forecasts, 14.5 MB for proposal construction and 46.2 MB for live command-array appends. Cumulative allocation grew slightly, by about 0.7%. FAST50 remains open, and the 50 ms activation was preserved. [Matched H benchmark and decisions](../../../data/experiments/speedway234/hybrid/benchmark)


## Sporting protocol

The search starts 45 m before the preceding exit. Its branch point is a reached review in that bend. Both the outward-alignment window and the entire approach, slide and next recovery belong to the same candidate. Each stage attempts 60 proposals. The first changes line, countersteer lead, Drive buildup and release, rider load target and exit drive together. The second keeps the varied preceding-bend policy and retunes entry and exit around selected complete or longest candidates. Timed outputs still require the whole next bend plus 22 m. Linked two- and four-straight attempts preserve a single unbroken controller; the later autonomous experiment uses the same policy live from its initial rolling equilibrium.

The corridor measurement counts accepted path meters with a complete swept outside margin, controlled lateral velocity and roll rate, positive actual tangential acceleration and front support. It also retains the longest contiguous accelerating interval and counts large steering-rate corrections accompanying lateral motion. An outward coordinate maximum has no sporting value in this score.

The first unguarded C search attempted 60 unique discovery and 60 unique recourse histories. None completed the next bend and +22 m. The highest discovery peak was 105.16 km/h and the highest recourse peak was 99.49 km/h. The longest verified outside acceleration corridor was zero in both stages. Seventy failures stopped on the 120-advance budget, 33 on the immediate swept hard-part forecast and the remainder on inherited controller or boundary stops. A stall in the online certificate and a physical instability remain distinct failure classes. [Unguarded complete-sequence search](../../../data/experiments/speedway234/sport/sport.json)


The guarded search retained 60 unique discovery and 60 unique downstream recourse histories. Three discovery candidates and 33 recourse candidates completed the first straight, whole bend and recovery marker. Recourse-18 gave the highest **new qualified** peak, 94.63 km/h, and the fastest complete matched maneuver, 12.514 s. That saved 0.358 s (2.78%) versus the neutral H control. Its estimated horizontal mean was 75.80 km/h, with 66.60 km/h minimum in the bend, 77.25 km/h exit speed, 2.143 m boundary clearance and 12.05 mm hard-part clearance. The highest incomplete H discovery run reached 102.35 km/h. The previously reproduced B-100-0 102.24 km/h qualification remains above the new result.

Six guarded proposals completed both tested bends and two completed four consecutively from the local dev root. The latter four-straight peaks ranged from 91.85 to 92.71 km/h. No linked run satisfied the 105 km/h fast-straight definition. The 110–120 km/h gates and standing-start escalation consequently remain closed. The selected fast recourse configuration stopped at 468.98 m when run autonomously from the rolling root. The matched local success did not transfer to the earlier lap trajectory. [Guarded sporting search and autonomous transfer](../../../data/experiments/speedway234/hybrid/sport)


The conservative follow-up scaled the coordinated changes to 1.5–37.5% around a neutral H maneuver with the same seed. Fifty of 60 unique command histories completed. Anchored-18 was fastest at 12.683 s versus 12.872 s for the neutral maneuver, a 1.47% reduction. Estimated horizontal mean speed rose from 73.97 to 75.16 km/h over the matched window. Its ordinary-straight peak was 92.44 km/h, exit speed 76.00 km/h and bend minimum 66.80 km/h. Minimum hard-part clearance fell from 18.34 to 4.20 mm, which limits how readily the improvement can be transferred. It recorded 35 rapid steering steps with appreciable lateral velocity and no contiguous outside accelerating corridor. The result qualifies a modest local time improvement in this MODEL experiment. It does not qualify the 105 km/h sporting gate. [Anchored proposals, neutral control and accepted trajectories](../../../data/experiments/speedway234/hybrid/anchored)


The anchored winner also failed its independently controlled rolling transfer. It completed one timed lap at 18.445 s, then stopped at 519.48 m on the orientation forecast. None of the three sporting searches demonstrated sustained acceleration in the specified outer corridor. In the matched Recourse-18 straight profile, actual tangential acceleration briefly reached 6.28 m/s², but the sampled mechanical footprint edges stayed at least 2.18 m from the nearer boundary and the track-relative offset ranged from 7.11 to 8.45 m. The gain came before the required near-boundary corridor. As a result, neither the root-anchored local gains nor the 20-start neutral policy screen can qualify a faster autonomous heat. [Anchored autonomous follow-up](../../../data/experiments/speedway234/hybrid/online)


## Frozen neutral robustness and rider skill

The numerical policy and acceptance guard were frozen before a second disjoint 20-start series. Each start was independently equilibrated, with declared speed and lateral offsets, rider mass changes and a small soil sensitivity in five trials. H completed 20/20 four-lap runs plus the post-marker. Median four-lap time was 72.241 s, with a 72.171–72.529 s range. The lowest boundary and hard-part margins were 1.645 m and 16.54 mm. Across the 20 runs H issued 811 learned commands in 25,705 decisions. The concurrent held stress recorded 4,499 deadline misses and a maximum 614.30 ms. The two dedicated nominal repeats above are the cleaner FAST50 test. Both measurements fail the zero-miss criterion.

The skill screen compared three paired starts at each of three levels. Skill changes steering precision, preview, roll response, rear-slip response, line preference, decision delay and domain risk. Every rider retained the same physical actuators and tyre force law. The reference level issued commands with 50 ms activation. Club and developing runs added 16 and 34 ms of decision latency respectively, on top of the same actuator interval. All reference runs completed. The club bundle reached 463.45–469.10 m and all developing runs stopped between −9.05 and +1.53 m. The three pairs support ordered consequences in this scenario, but the attributes were changed together and these small experiments do not calibrate individual skill effects. [Frozen H held states, skill pairs and accepted trajectories](../../../data/experiments/speedway234/hybrid/held)


## Native bridge design

The bridge runs through the original Box2D `ContactAdapter` at a common clock, canonicalizes rider order and consumes actual post-contact velocity and spin. It runs one isolated and two equivalent two-rider contact arrangements, plus two avoidance controls on the existing WorldRunner. Native planar observations cannot satisfy the new proposal preconditions. They lack spatial roll and pitch, rider momentum and the geometry needed to transfer contact impulses into exact C without duplicate integration. The adapter returns an explicit abstention rather than supplying invented states or applying a prior plan after contact. No H53-L shared-world race qualifies unless those missing physical observations and impulse transfers are addressed.


The isolated body held the same total planar momentum and kinetic energy over 81 samples. The synthetic two-rider contact stressed the interface with 80 m/s transverse closing speed. It produced 13 manifold observations and two solved points, preserved measured aggregate planar momentum across all snapshots, and lost kinetic energy from 454.40 to 298.72 kJ. With 142 kg per body, the net planar impulse on rider 1 was about (−734, +4,379) N·s and the other rider received the opposite impulse. Reversing input rider order produced the same recorded frames after canonical rider ordering. The original two-rider avoidance control prevented contacts in its scenario. Without avoidance it returned three contact records and 123 manifold observations. These outcomes validate native observation and arbitration plumbing. They do not validate transplanting the learned controller. The adapter abstained at every recorded snapshot, so the four-rider escalation gate stayed closed. [Native bridge and avoidance controls](../../../data/experiments/speedway234/native)


## Historical source-hash check

Both frozen protocols expect the normalized SHA-256 from `c5cd35e37e7f44d877067671577e4e4cddc56ccf`. Study #203 commit `cf56aff36763e4eca526d1ad4a56e4d28dae6374` changed the world-construction call in `ContactAdapter.cs` from the Box2D constructor to its construction-budget wrapper. The normalized hash from that commit matches both the #234 base and this worktree. Both exact older checks were run independently and failed on the same first comparison. The older checks therefore report a pre-existing lineage difference at this file. Historical receipts and the adapter source are preserved. [Source-hash lineage](../../../data/experiments/speedway234/regression/legacy-source.json) · [Historical test receipts](../../../data/experiments/speedway234/regression/historical.trx.gz)


## Answers and model selection

1. **Why balance fails before speed has fallen.** The faster prefix keeps full Drive and a different actual steer nearly 49 m before the bend. The front unloads while rear longitudinal force and slip increase. Later turn-in must steer translational momentum with reduced reserve. At different speeds the path runs out of orientation, ground clearance or future control authority. The acceleration prefix and paired actions support the causal direction. The finite action sets do not bound every mechanically possible path.
2. **Can earlier preparation help?** Yes within the tested lower-speed envelope. Changing the preceding bend, Drive buildup and controlled entry produced a faster complete matched sequence and legal linked passages. The tested starts did not establish a complete maneuver above 105 km/h.
3. **Do verified techniques reduce online cost?** A library moves discovery offline and can propose quickly, but the two standalone versions lacked repeated viability. In the successful guarded version only about 3% of commands used it. The repeated dedicated runs showed little wall improvement and slightly more cumulative allocation. Inherited inverse and accepted physics still dominate.
4. **Can racing use the outside acceleration corridor?** The measured longest corridor was 0 m at the declared swept, balance and actual acceleration thresholds. Several maneuver times improved through other control choices.
5. **Highest new qualified peak.** 94.63 km/h in Recourse-18, followed by the full bend and recovery marker. The prior 102.24 km/h B reference still qualifies.
6. **Can the faster techniques repeat across four autonomous laps?** Neutral H completed both nominal repetitions and 20 new four-lap runs. The faster local winners failed autonomous transfer before finishing two laps. Linked four-straight dev results remained below the fast definition.
7. **Does FAST50 pass?** No. Both H nominal repeats missed three deadlines. Late reviews occurred in the shared inverse as well as occasional learned-action or host work. The activation model retained 50 ms for the reference rider.
8. **Does H53-L operate in a shared world?** The native observation bridge and collision tests ran deterministically. The bridge explicitly abstained where it lacked the spatial state and contact impulse representation H53-L needs. The experimental controller has no native shared-world qualification.
9. **Simplest credible configuration.** Keep exact C with the original 33 ms `refine-10` inverse, B drivetrain, no extra soil resistance and 2.5 ms accepted clock as the experimental game-physics baseline. Retain H, the library and the matched high-speed data for development. The measured sporting, memory, timing and integration results do not support product promotion.


## Independent four-rider workload

The timed rounds include live controller reviews and their accepted spatial integration. Command-only validation occurs after each timing window. The independent serial and parallel H workloads produced identical accepted motion per rider. Allocation is the sum of rider execution-thread allocations and includes reclaimed memory.

| Workload | Full completions | Wall (s) | Process CPU (s) | Cumulative allocation (GB) | Worst decision (ms) | FAST50 misses |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A four riders, four workers | 4/4 | 40.28 | 151.75 | 106.05 | 219.17 | 78 |
| H one rider, one worker | 1/1 | 34.85 | 34.84 | 26.65 | 58.77 | 2 |
| H four riders, one worker | 4/4 | 140.36 | 138.36 | 106.62 | 93.46 | 14 |
| H four riders, four workers | 4/4 | 40.44 | 151.14 | 106.62 | 276.55 | 64 |

Four workers achieved 3.47× the serialized H throughput, or 86.8% scaling efficiency. The four-rider 30 s target remained open. These jobs contain no mutual contacts. The prototype B previously appeared much cheaper because all four runs stopped before completing the first bend. Its measured short-run times do not establish a four-rider throughput gain. [Guarded independent measurements](../../../data/experiments/speedway234/hybrid/multi/multi.json) · [Prototype independent jobs](../../../data/experiments/speedway234/multi/multi.json)

## Reproduction and test state

Build `tools/speedway-h26/H26.csproj` in Release. The executable runs on .NET 8. From the repository root set the MODEL gate `SPEEDWAY_BOX2D_NO_WORLDS=1` for `dotnet <build>/H26.dll learn-234 . <output> <stage>`. Use separate directories for `baseline`, `causes` and `train`. Apply `python tools/speedway-h26/annotate234.py <train>` to retain the separate early-preparation tag review. Pass that training directory as the final argument to `benchmark`, `sport`, `held` and `multi`. For H, use `hybrid` instead of `benchmark`, `sport-hybrid` for the two main stages, and `sport-anchored` for the conservative follow-up. For `anchored-online`, pass the training directory followed by the path to `anchored.json`. Keep `benchmark`, `held` and `multi` as siblings within the applicable output family. Run runtime campaigns sequentially, apart from offline search and test compilation. Run the separate `native` stage with the MODEL gate unset and a fresh Box2D construction ledger. Five native worlds were used. `results234.py` verifies the archive and `plot234.py` regenerates the measured causal profiles.

The Release driver built with zero warnings and errors in the isolated benchmark output. The matched MODEL selection completed 78 cases with 68 passes and the same ten Box2D construction guards as on the parent. Both new compact-FIFO tests passed. The separate existing native-world selection completed 20/20. The matched and native selections provide the test result for #234. No full-suite outcome is claimed. [Test runner and lineage receipts](../../../data/experiments/speedway234/regression)
