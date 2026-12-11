# Study #240 H59-A — Adaptive lateral authority and competitive cornering

The unchanged three-axis reduced plant passed the **75 km/h cornering band** and completed a standing-start four-circuit run in **69.636 s at 10 ms**. The same race policy finished at 5 and 20 ms. Its ordinary-straight peaks reached **87.5 km/h**, and its fastest standing run continued through all eight bends and their recovery markers. Only **5 of 24** held starts completed with the fast policy, so this is a nominal performance result. Exact C remains the experimental mechanical reference. H25 remains the default. The branch starts directly at `485b834cd0cfdd96f161900d4230b41f5ca2a4bf` and is unmerged. [Evidence index](../../../data/experiments/speedway240/README.md) · [Plots](../../../data/experiments/speedway240/response.png)

## Frozen controls and the 6.5 m/s² limit

All nine archived standing, rolling, band and race tapes reproduced their state digests, terminal states and minimum clearances. Re-running the four previous speed stages reproduced all 16 feedback histories, including all four 70 km/h boundary refusals. The 31 two-second three-axis equilibrium witnesses reproduced, together with the matched established-slide and full-Drive launch references at all three meshes. The hard-part certificate tests and 91 inherited MODEL outcomes reproduced in regression. [Baseline receipts](../../../data/experiments/speedway240/baseline) · [Regression](../../../data/experiments/speedway240/regression)

At 70 km/h a 35 m radius needs 10.80 m/s² and a 40 m radius needs 9.45 m/s². Four matched settings each received the original clamp, the four higher fixed clamps, and five combinations of contact/viability limits, atlas lean and forecast scoring. The originally frozen 6.5 m/s² rows are state-digest identical. The commanded value shapes the lean reference. Dynamics and the path controller can generate actual acceleration above that value. At the original 6.5 cap the four 70 km/h rows delivered bend medians of **6.67–8.22 m/s²** and stopped at station **562.2–573.7 m**, before the physical exit at 610.56 m. Their intact clearance evidence supported a controller-side intervention.

| Same 70 km/h settings | Completed bend and +22 m | Qualified band |
| --- | ---: | ---: |
| Fixed 6.5 m/s² | 0/4 | 0/4 |
| Fixed 8 m/s² | 0/4 | 0/4 |
| Fixed 10 m/s² | 1/4 | 1/4 |
| Fixed 12 m/s² | 3/4 | 2/4 |
| Fixed 14 m/s² | 3/4 | 2/4 |
| Contact capacity | 0/4 | 0/4 |
| Contact and viability | 0/4 | 0/4 |
| Viability plus atlas lean | 0/4 | 0/4 |
| Viability plus lateral forecast | 2/4 | 2/4 |
| Viability plus atlas and lateral forecast | 1/4 | 1/4 |

Raising only the cap demonstrably recovered a complete bend. In the matched setting that passed at 10 m/s², median actual inward acceleration rose to **10.19 m/s²** and the 95th percentile to **11.52 m/s²**. The 14 m/s² arm recovered no extra band qualifiers over 12. The new nominal race winner uses contact-limited authority up to 12.80 m/s² together with additional trajectory scoring and independently chosen straight and bend objectives. [Matched requests, roll and angular momentum, force use and rejected states](../../../data/experiments/speedway240/interventions)

## Controller and sustained inward force

The opt-in controller receives active control and the complete previously issued activation array from the runner. Its delay forecast uses the actual command cursor and advances the plant for 50 ms. New requests are applied in candidate forecasts only beyond that interval. The review remains 60 ms. The queue invariant is tested with a previously issued deferred command and another activation beyond the preview. The final acceptance uses the same full-footprint and hard-part geometry certificates.

The contact-limited arm estimates available front lateral force and the remainder of rear combined-force capacity using actual wheel support and longitudinal load. The viability arm also accounts for rigid-part clearance and inward roll rate. Roll goals remain part of the steering/Drive score alongside achieved velocity curvature, outward speed, projected outer reserve and longitudinal progress. The atlas arm interpolates the 31 measured-equilibrium residuals relative to a simple lean estimate, with corrections for rider displacement, sideslip, front load fraction and boot roll moment. Atlas-only ablations performed poorly on the four matched 70 km/h settings. Some combinations with forecast scoring recovered a qualified bend. The selected nominal race policy uses the simpler lean objective. It couples it with the better lateral forecast and an approach speed target planned independently of bend speed.

The completed higher-minimum 75 km/h witness sustained **11.93 m/s² mean inward acceleration over two seconds** and **12.05 m/s² over one second**. Its instantaneous peak was **17.60 m/s²**. The quickest 75-band witness sustained **11.81 m/s² over two seconds** with a lower instantaneous peak of 14.30 m/s². These are trajectory-derived measurements. The latter had median chassis-to-travel and rear slip angles of **6.33°** and **7.15°**. [Sustained acceleration calculations](../../../data/experiments/speedway240/analysis.json) · [75-band replay](../../../data/experiments/speedway240/frontier/frontier-75-37.json.gz)

## Corner bands, straight speed and slide

The pass gate used the full physical bend, exit plus 22 m, minimum bend speed at least four km/h below the stated band and a recovery speed gain above 1 km/h. Search varied preview, roll response, Drive objective, line, posture and boot actuation with a fresh propagation of the complete command history for every proposal. Equivalent issued histories were deduplicated.

| Stage | Qualified / unique | Quickest qualified time | Minimum bend speed on quickest |
| --- | ---: | ---: | ---: |
| 65 km/h | 18/72 | 14.687 s | 64.8 km/h |
| 70 km/h | 4/72 | 14.331 s | 70.6 km/h |
| Initial 75 km/h | 0/72 | — | — |
| Focused 75 km/h | 5/72 | 13.857 s | 72.71 km/h |
| 80 km/h | 0/72 | — | — |

The focused 75-band run at **73.92 km/h minimum** took 14.109 s and reached 78.70 km/h at +22 m. In the 80 km/h stage, 56 boundary, nine hard-part and seven sustained front-support refusals prevented completion. Two diagnostic candidates carried at least 76 km/h on their accepted bend prefixes. The venue gate stopped there, so 85 and 90 km/h bend qualification remains open. The certified 90 km/h local equilibrium inherited from the atlas remains separate from the venue result. [Focused interventions and band telemetry](../../../data/experiments/speedway240/frontier)

With independent straight and corner targets and a physically reached rolling source, the 80-target search produced 20 qualified bend/recovery histories out of 60 and achieved **83.19 km/h**. The 90-target search produced 18/60 qualified bend/recoveries with a **87.47 km/h** best certified straight peak. The larger **89.35 km/h** peak belonged to an incomplete history. The search stopped before 100–110 km/h campaigns because the 90-target pace criterion fell short. Adaptive line steering used the physical width fraction, widening the requested line on the straight and settling inward through turn-in. The winning race line used a bend fraction near 0.465 and a straight offset increase up to 0.142 of local width. Those are controller objectives. Physical travel and clearance were measured from the propagated XY trajectory. [Flying straight stages](../../../data/experiments/speedway240/frontier)

Powered inward sliding required applied Drive at least 0.30, inward acceleration at least 1.5 m/s², chassis-to-velocity angle at least 0.07 rad, rear slip angle at least 0.09 rad and positive rear wheelspin slip at least 0.05. The selected slide-focused complete bend held **4.19 s continuously**, with **5.02 s total**, a **69.52 km/h** bend minimum and a 14.748 s complete maneuver. A 75-band witness held 0.96 s continuously with 3.54 s accumulated. High-Drive and full-Drive evidence on selected incomplete trajectories reached 1.21 s and 0.06 s accumulated in the first 75 km/h screen. No sustained full-Drive slide completed a bend and recovery. The race winner generated useful partial-Drive slip and prioritized speed and recovery over slide duration. [Selected complete powered slide](../../../data/experiments/speedway240/campaign/slide-09.json.gz) · [All focused search summaries](../../../data/experiments/speedway240/campaign)

## Full-Drive launch and landing

On the frozen input, exact C reached approximately **68.4 mm** front gap and completed. In the reduced 10 ms run the original guard stopped at **0.44 s**. At the rejected step the front gap was **11.94 mm**, the rear gap **−10.05 mm**, rear load **1.52 kN**, pitch **0.017 rad**, pitch rate **0.034 rad/s** and hard-part clearance **185 mm**. A short forward preview using issued commands only found no verified landing for uninterrupted full Drive before the bounded air envelope. Front lift itself was real in the reduced geometry. The differences in pitch, load and flight timing preclude a one-to-one interpretation of the old timer against exact C.

An experimental landing gate examined actual gap, pitch dynamics, rear support, angular state and remaining clearance. It required at least 24 ms of restored front load and touch after the delayed issued action, while enforcing the bounded lift/ground limits. Roll-off combined with active forward rider movement produced **11, 10 and 10** completed 1.8 s launch outcomes at 5, 10 and 20 ms. The unchanged full-Drive input still failed at all three meshes. The sporting controller retained the original front-support predicate. [Matched wheel-gap histories and deterministic landing replays](../../../data/experiments/speedway240/wheelie)

## Linked runs, race cost and robustness

Twenty-one of 27 shortlisted policies completed the two-bend trial. The fastest nominal standing policy from the four-circuit screen also qualified at all meshes. At 10 ms it crossed the circuit checkpoints at **20.099, 36.601, 53.110 and 69.636 s** and completed the last recovery at **71.700 s**. Across the eight bends, entries were **75.9–80.4 km/h**, minima **67.1–67.4 km/h** and +22 m speeds **83.2–83.9 km/h**. Minimum swept boundary and hard-part clearances were **1.624 m** and **27.7 mm**. The rolling-start comparison completed four circuits in 66.267 s. The same controller on R2 plus boot completed the standing case in 69.832 s. [Race classification, commands and complete XY traces](../../../data/experiments/speedway240/race)

| Standing winner | Four circuits | Wall / process CPU | Plant / geometry / controller thread CPU | Cumulative allocation | Decisions | P50 / P95 / P99 / max | FAST50 misses |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 5 ms | 69.641 s | 3.357 / 3.438 s | 0.094 / 2.391 / 0.859 s | 819.0 MB | 1195 | 0.677 / 0.706 / 0.850 / 1.238 ms | 0 |
| 10 ms | 69.636 s | 2.062 / 2.109 s | 0.063 / 1.156 / 0.844 s | 700.7 MB | 1195 | 0.674 / 0.699 / 0.871 / 1.053 ms | 0 |
| 20 ms | 69.622 s | 1.645 / 1.688 s | <0.016 / 0.750 / 0.875 s | 663.8 MB | 1195 | 0.675 / 0.698 / 0.824 / 12.588 ms | 0 |

Measurements use the same warmed host and include simulation through eight recoveries. Decision latency measures the live controller call. Thread CPU has coarse OS accounting at these durations. Cumulative allocation measures allocation traffic. The paired #239 model ran the 10 ms workload in 3.380 s wall time with a slower 87.339 s simulated race. Four independent 10 ms riders took **2.233 s wall and 8.891 s process CPU**, with zero 50 ms misses across 4,780 decisions. Their workloads used separate physical states and common immutable fixtures. Native shared-world racing remains a separate qualification.

The selected controller and comparison controller were frozen before **24 matched holdouts**. Nine cases were physically prepared rolling starts and fifteen were legal standing states. Three rolling preparations stopped during launch. Their tapes and reasons are retained, and the same original standing state was used for both policies on those IDs. Cases vary position, rider mass, posture and small angular disturbances. **5/24** completed with the fast policy and **6/24** with the control. The five paired completions were a median **17.68 s** faster with the new policy. The candidate recorded 14 hard-part refusals and five boundary refusals. Nearly all occurred during launch or early balance, before the relevant 70–75 km/h authority demand. This is the main obstacle to advancing from nominal performance to a game default. Advance the contact-limited policy at **10 ms** as an opt-in experimental controller. Retain the 5 ms witness, 20 ms diagnostic and both comparison plants. [Frozen conditions, preparation histories and individual outcomes](../../../data/experiments/speedway240/holdouts)

## Reproduction and CI

Release restore and build succeeded with warnings as errors. All **91 inherited MODEL outcomes** and their failure reasons reproduced. The new FIFO test passed, yielding **82 passes and 10 expected Box2D guards**. The native-control selection passed **28/28**. Each of the **3,275** discovered test cases belongs to exactly one CI responsibility. Local full checkout ran out of disk while materializing historical evidence. The hosted workflow uses full checkout and supplies the historical validation of the published SHA. Historical fixtures and expected hashes are preserved. [Local regression receipts](../../../data/experiments/speedway240/regression) · [Hosted CI runs for this branch](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-240)

Build `tools/speedway-h26/H26.csproj` and run `dotnet H26.dll authority-240 . <fresh-output> <mode>`. Modes include `baseline`, `intervene`, `campaign`, `frontier <campaign-directory>`, `race <frontier-directory>`, `holdout <winner.json>`, `wheelie` and `replay <archive>`. Run `python tools/speedway-h26/results240.py data/experiments/speedway240` to validate the evidence manifest. The archived replay digests and swept minima cover the complete accepted trajectories at each mesh.
