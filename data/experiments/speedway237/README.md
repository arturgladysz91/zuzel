# Study #237 evidence

See the [report](../../../docs/experiments/speedway237/REPORT.md) and [measured response figures](performance.png).

- `exit` contains the exact five C-family reference receipts, reached crossing and legal review states, pre-activation clearance checks, and A–D continuation archives.
- `settled` contains the A-0 recourse, with original-root linked times and actual-path, loss, release and swept measurements for selected runs.
- `mechanics` contains the reference and independent matched tests, exact C tapes, mapping and moment breakdown, plus seven reduced variants at 5, 10 and 20 ms. Short files preserve both initial contact snapshots and first propagated force probes.
- `rotation` contains same-input rear and crank gyro, cross inertia and boot ablations, and the 5, 10 and 20 ms checks of the selected compact coupling-plus-boot combination.
- `cost` contains same-host equal-accepted benchmarks for C, R0, R2 and R2 plus boot.
- `envelope-recheck.json` contains reconstructed curvature/heading and the comparison of hypothetical flat force demand against accepted motion. The prior bank sensitivity remains hypothetical.
- `analysis.json`, `manifest.json` and `regression` contain the summarized measurements, SHA-256 file hashes and local MODEL regression evidence.

The crossing and the permitted review are distinct accepted states. Reported speed and position use accepted states. Sweep fields are lower bounds over accepted intervals. Force and moment probes carry their respective frame in the field definitions and report. Common-interval errors integrate absolute error over the overlapping accepted physical time, and full-case qualification separately requires the complete requested horizon. A smaller error for a short failure is therefore insufficient. Linked time uses the original B-root, not the last fork’s timestamp.

The `independent` directory records a fresh mechanical and timing comparison, the 50 ms activation-delay audit of five exact-C tapes, and the local MODEL and native-control TRX receipts. The native control measures the existing Box2D path. Reduced R remains separately unqualified for native Box2D.
