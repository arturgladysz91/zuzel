# Study #232 evidence

The [report](../../../docs/experiments/speedway232/REPORT.md) explains the H51-G experiments, the source evidence and the qualification limits.

| Files | Contents |
| --- | --- |
| `protocol.json`, `seeds.json.gz`, `pge-context.json` | Physical configuration, reached states and stock command queues, and observed heat-level speed and time distributions |
| `mechanics.json`, `sensitivity.json`, `convergence.json`, `pulses/` | 552 delayed interventions with force and energy ledgers, canonical accepted steps, command history and replay digests |
| `references.json`, `recovery-21-drive-audit.json` | Command-only reference replays and reconstruction of the principal 98.90 km/h Drive release |
| `racing/`, `racing.json`, `speed/`, `speed.json` | Individually retuned controller runs and variant-generated high-speed continuations with independent replay |
| `summary.json`, `forecast-errors.json`, `mechanics-and-racing.png` | Aggregates, reduced forecast validation and visualization |
| `runtime.json`, `independent-motorcycles.json`, `held-results.json` | Same-host one-worker benchmark, measured independent-plant scaling, and four new frozen-policy starts |
| `held-comparisons/` | The same four matched starts under B and E with their frozen policy, full command history, accepted schedules and motion digests |
| `regression/`, `manifest.json` | Matched test receipts and SHA-256 of every archive file |

Elapsed times and acceleration use seconds and metres per second squared. Speed labels ending in `Kph` use km/h. The `SourceBandKph` label is the requested evaluation band. `SourceSpeedKph` derives from the actual variant propagation and `PeakKph` from the continuously accepted run. Local completion requires the entire following bend, 22 m beyond it, strictly positive hard-part clearance, and swept boundary clearance of at least 0.50 m.
