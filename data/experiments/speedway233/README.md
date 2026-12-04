# Study #233 H52-R evidence

The [study report](../../../docs/experiments/speedway233/REPORT.md) documents the model, comparison protocol and measured gates. `summary.json` records the archive checks and `manifest.json` pins file sizes and SHA-256 digests. JSON GZip members open as ordinary UTF-8 JSON.

| Directory | Evidence |
| --- | --- |
| `baseline` | Command-only replay receipts for the 12 A/B/E holdouts, two sporting references and 60 matched pulse episodes. Full prior command tapes remain in the pinned Study #229 and #232 archives. |
| `sustain` | All 240 held or live plant experiments with complete windows, stop labels, state, pending commands and work partition. |
| `mesh`, `mesh-lap` | Aligned 1.5 s motion/error clips, launch rig and live one-lap timestep comparison. |
| `runtime` | Five nominal same-host runs with CPU, latency, allocation, accepted schedules, command-only replays, missed-review state and geometry/drivetrain counters. |
| `forecast` | Slow, representative and stressed matched reviews, command choices and authoritative clearance verification. |
| `primary-repeat`, `fast-primary` | Dedicated repeated 33 ms controls and the 22 ms primary steering inverse, with full motion and deadline receipts. |
| `race`, `recourse` | Two 60-proposal sporting stages, all drive/steer/posture command histories and rejected-state telemetry. |
| `robust` | The frozen policy and holdout design, 20 new four-lap runs and three matched rider-skill traces. |
| `multi` | Four independent live controllers, serialized and parallel, and a single-rider workload. |
| `native`, `regression` | Separate existing shared-world contact control and actual test runner receipts. |

A tape's `Seed` holds physical state and reference station. Each command contains its request and physical activation times. `Schedule` records accepted substeps. The command-only replay uses the declared clock and command history, then hashes the newly produced schedule, states, dynamics and end state. A controller refusal remains a declared end of command history. A command-only match therefore validates the mechanical replay to that stop. Stored sampled `Profile` rows provide positions, speed, Drive, yaw, roll, loads, slip and swept margins. The two sporting searches preserve stricter raw stop labels in their scorecards.
