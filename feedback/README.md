# Feedback

User feedback, tagged for reference. Each entry has a short summary followed by the original text, unedited.

- Tags (`FB-<n>`) are global, sequential and never reused; an entry keeps its tag if it moves between files.
- Entries are grouped by domain, one file per domain. The topic label after the tag is a finer grouping.
- How to add feedback: `.claude/skills/feedback/SKILL.md`.

## Domains

| File | Domain | Covers | Tags |
|---|---|---|---|
| [content-pipeline.md](content-pipeline.md) | Content pipeline | Content formats, schemas, code generation, content loading. | FB-01, FB-11 |
| [designer-tooling.md](designer-tooling.md) | Designer tooling | Tooling UI, balance profiles, data exploration, designer-facing options. | FB-02, FB-14, FB-17, FB-18, FB-19, FB-20 |
| [gameplay.md](gameplay.md) | Gameplay and simulation rules | What the game does: genomes, tests/scenarios, behavior alternatives. | FB-03, FB-04, FB-05, FB-15, FB-16 |
| [code-architecture.md](code-architecture.md) | Code and architecture | Code quality, data structures, libraries, simulation architecture. | FB-09, FB-10, FB-12, FB-13 |
| [docs-process.md](docs-process.md) | Docs and process | Spec documents, formatting, working process. | FB-06, FB-07, FB-08 |

## All entries

| Tag | Domain | Topic | Summary |
|---|---|---|---|
| FB-01 | [content-pipeline](content-pipeline.md) | `content-format` | JSON is not optimal for game content. Use Parquet or another fitting alternative. |
| FB-02 | [designer-tooling](designer-tooling.md) | `tooling-ui` | Besides the game GUI, build a tooling UI for designers. They must be able to add and edit content, and... |
| FB-03 | [gameplay](gameplay.md) | `test-scenarios` | More arena shapes/obstacles as extra tests; configurable test count; many unbiased viability tests. |
| FB-04 | [gameplay](gameplay.md) | `genome-everything` | Contact damage (default 1), knockback and every ball/entity behavior must be genomes. |
| FB-05 | [gameplay](gameplay.md) | `design-toggles` | Timer -> strike alternatives; designer-switchable behavior options with no leftover code. |
| FB-06 | [docs-process](docs-process.md) | `docs-decisions` | decisions.md mixes game design decisions with implementation decisions. |
| FB-07 | [docs-process](docs-process.md) | `docs-formatting` | The .md formatting is hard to read in VS Code. Optimize for that use case; no extensions can be installed. |
| FB-08 | [docs-process](docs-process.md) | `process` | Going straight into development was not wanted, though the initial prompt contributed to that mistake. |
| FB-09 | [code-architecture](code-architecture.md) | `code-cleanup` | Unused `using` for genomes in `content/balanceconfig.cs`. |
| FB-10 | [code-architecture](code-architecture.md) | `records` | ContentDatabase looks like it could be a record. Why not here? The same goes for ContentDtos. |
| FB-11 | [content-pipeline](content-pipeline.md) | `codegen` | Code generation for content models from the JSON, schema tests and content integrity checks. |
| FB-12 | [code-architecture](code-architecture.md) | `data-oriented-sim` | The OOP approach is easier to read and work with at points, but running the simulation should use a... |
| FB-13 | [code-architecture](code-architecture.md) | `libraries` | Review external libraries instead of in-house systems (e.g. physics). |
| FB-14 | [designer-tooling](designer-tooling.md) | `designer-tools` | Designer toolkit: balance profiles, monster manual editor, data explorer with graphs; evaluate SQLite. |
| FB-15 | [gameplay](gameplay.md) | `genome-everything` | Monster homing degree (steering toward enemies) should be a physical genome, with a lower default than the... |
| FB-16 | [gameplay](gameplay.md) | `global-passives` | Passive genomes can also be global modifiers that affect everything the monster does. Example: "burning... |
| FB-17 | [designer-tooling](designer-tooling.md) | `balance-profiles` | The profile settings lack knockback and area/range configs. This may be a gap in the game itself;... |
| FB-18 | [designer-tooling](designer-tooling.md) | `balance-profiles` | Options to customize formulas (not only numbers) are good additions to profiles. |
| FB-19 | [designer-tooling](designer-tooling.md) | `balance-profiles` | Profiles can't customize specific game content yet, e.g. changing numbers for some species or genomes. |
| FB-20 | [designer-tooling](designer-tooling.md) | `behavior-toggles` | Toggleable behavior should have its own section in profiles. Examples: default weapon tangibility, weapon... |
