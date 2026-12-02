# Study #229 evidence

See the [study report](../../../docs/experiments/speedway-h48-s/REPORT.md) for definitions, qualification, findings and commands. Speeds are km/h. Stations, position and clearances are in metres. Work is in joules. Signed inward acceleration is the leftward normal to the current horizontal velocity. A positive tyre loss denotes dissipation.

| Directory | Evidence |
| --- | --- |
| `references` | 14 independently regenerated #228 canonical reference receipts with dynamics digests and measured profiles |
| `screen` | 60 matched approach probes, physical initial conditions, force and energy measurements, command tapes, rejected candidates and coast convergence |
| `audit` | The shaft, tyre, boot, rider and whole-system ledgers, including partial-Drive deceleration on complete reference maneuvers |
| `preparation`, `refine` | Later Drive release and the matched, small-trim experiment on the first straight |
| `extension`, `followup`, `limit` | Matched second-straight continuations, independently observed finish thresholds, and measured XY, speed and Drive profiles per proposal |
| `autonomy` | Nominal guard runs, pre-holdout freeze, four fresh starts and the replayed transfer profiles |
| `replay` | Free canonical command-only process receipts, with accepted `Before` and `After` state series for selected runs |
| `runtime`, `regression` | Dedicated baseline timing and matched gated test receipts |

Proposal counts include coincident commands where station cutoffs landed on the same review. For replay, `Seed` includes the active command and its queue index. `Tape` retains the issued chronology and future activations. `Schedule` records the accepted intervals for checksum comparison after a command-only replay. Rejected states and controller refusals are reported separately from the last accepted mechanical state.
