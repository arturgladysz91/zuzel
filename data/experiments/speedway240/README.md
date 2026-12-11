# Study 240 evidence

- `baseline/` contains the frozen controls, regenerated local equilibria and exact/reduced reference receipts.
- `interventions/` contains 50 matched limit and controller-shaping experiments with horizon telemetry and replay evidence.
- `campaign/` and `frontier/` retain all unique proposal summaries and selected trace archives for the corner, straight and slide experiments.
- `wheelie/` contains exact-C front-gap history, the original reduced guard, the landing-viability ablation and the issued command histories.
- `race/` contains linked-bend and four-circuit classifications, per-bend speed and recovery profiles, measured live CPU and FAST50 results, and the frozen winning policy.
- `holdouts/` contains the paired 24-case evaluation and all reached rolling preparations, including refused attempts.
- `regression/` contains MODEL, native-control and CI discovery receipts.

Each selected archive contains a command-only replay receipt with the exact source, time settings, issued tape and terminal digest. `analysis.json` and `manifest.json` are recalculated by `tools/speedway-h26/results240.py`. The figure can be regenerated with `tools/speedway-h26/plot240.py`.
