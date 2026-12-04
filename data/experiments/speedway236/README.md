# Study #236 evidence

The [report](../../../docs/experiments/speedway236/REPORT.md) and [trajectory and mechanics plots](performance.png) describe the matched comparisons.

- `references` contains 22 replay digests, the two reached high-speed roots and the corrected track-width/footprint audit.
- `envelope` contains the 36 geometric lines, curvature, aggregate force allocation, prospective dissipation and four pace bounds.
- `exact`, `targeted` and `outside` contain the unique direct-control proposals, scorecards, physical refusal classes and command-only archives of the selected trajectories.
- `reduced` contains R parameters, matched C/R mechanics, mesh and parameter sensitivity, fixed-command same-host costs, and R feedback and optimized command histories.
- `runtime` contains the independent live A/C comparison and straight rolling checks at configured 66–130 km/h bench roots.
- `regression` contains the matched MODEL test receipt. `analysis.json` summarizes the evidence and `manifest.json` seals the file contents.

The exact-C command tapes carry the canonical absolute accepted-clock receipt and a physical-state digest. R archives carry their reduced seed, pending FIFO, mesh, clock, command history and replay digest. A race-like motion qualifies only at the recovery marker after the full following bend. Later-window exact scorecards retain cumulative path length, loss and time from the common root. Each straight peak and bend minimum is measured over its own window. Bounds on a prescribed path remain separate from plant motion. `Measurement.Fraction` uses the physical kerb origin. `Outer` is static footprint clearance and `SweptOuter` is its verified lower bound over the interval. Reported speed, state and spatial samples use the accepted interval endpoint; forces and work rates use the plant’s step evaluation.
