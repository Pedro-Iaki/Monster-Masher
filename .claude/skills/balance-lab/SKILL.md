---
name: balance-lab
description: Run the headless Chimera Lab to answer balance questions about fusion (score vs chimeric level, categories, loop exclusions, parameter effects) and record findings.
---

# Balance Lab

```sh
dotnet run --project tools/Chimera.Lab -c Release -- --fusions 50 --seed 1 --out lab-out
# options: --quality 1..5  --mutation None|Low|Medium|High|Extreme  --integrity 0..1
#          --count 0.4..1  --depth N (chain fusions N generations)  --species a,b (restrict parents)
#          --species-report (score every species in every scenario, plus pacing)
#          --profile NAME (apply a balance profile made in the app)
#          --record (run the same batch as the app and store it in data/runs, so it opens in the app)
#          --content DIR (run against a modified copy of content/)
```

Outputs `lab-out/summary.txt`, `offspring.parquet` (one row per generated offspring) and, with
`--species-report`, `species.parquet`.

Reading the results:
- **Score vs chimeric level** correlation should be clearly positive; if not, costs are mispriced.
- **Category distribution** should not collapse into one category.
- **Loop exclusion rate** above ~5% suggests a content combination that needs a whitelist/blacklist
  or an internal cooldown.
- Species report: every species should land roughly 60–160 in its best scenario (squad inflates scores).
- Pacing: most scenario fights should finish before the time limit (target 60–90% decided).

Experiment workflow: make a balance profile in the app, change the values, and run a batch there (or with
`--profile NAME --record`). The report compares it with a Default run and says which differences are likely real;
use 5 or more fights per scenario to judge small ones. Only then change the default (with a `D-xxx` entry citing
the numbers). *Copy* in the profile screen lists which file holds each default. Use `--content` for changes that
profiles cannot make, such as new genomes.

Record findings and any tuning of `content/balance.json` in `.spec/progress.md`, and add a
`D-xxx` entry when a placeholder value is changed deliberately.
