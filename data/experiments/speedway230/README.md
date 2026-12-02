# Study #230 evidence

See [the matched outside-line report](../../../docs/experiments/speedway-outside-230/REPORT.md) for the sporting results and reproduction commands. Each search folder contains one summary table and one compressed archive per candidate, including candidates that stopped early.

| Folder | What was propagated |
| --- | --- |
| `screen` | Outward positioning beginning in the previous bend, five width targets and five corner techniques |
| `refine` | The same width targets after preserving the original corner exit into the straight |
| `anchor` | A smaller line change around the previously successful fast turn-in policy, including its live control |
| `focus` | Small line, turn-in and Drive changes around a completed independent line |
| `isolate` | Width, turn-in and Drive changed one at a time around the completed line |
| `repeat` | Continuations of complete techniques through the next straight, bend and exit recovery |
| `replay` | Independent command-only digests and accepted states for selected witnesses |
| `regression` | The gated spatial and canonical test selection |

`CentreOuterMeters` is the horizontal distance to the outer edge along the road normal at the projected centre station. `FootprintOuterAlongNormal` also deducts the projected outward extent of the complete bike and rider at that sample. The separate swept clearance recorded in `Metrics.Boundary` comes from the exact track boundaries, complete capsules and between-step transport bound. A centre percentage and a swept clearance describe different quantities.

`Preparation` records the first three consecutive straight samples with inward velocity direction at least 0.025 radians from the road tangent, starting at least 5 m after the previous exit. `DriveReduction` records the first actual reduction of at least 0.12 from a preceding active Drive peak of at least 0.24. `Curvature` comes from inward acceleration and horizontal speed. `Radius` is the reciprocal of the absolute curvature and is null where curvature is effectively zero. Losses are positive joules or watts. The summary distinguishes last accepted states from direct physical rejections and controller forecast refusals.
