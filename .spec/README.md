# Chimera Prototype: Spec Index

This folder follows a spec-driven development (SDD) flow. The source game design lives in
[`docs/game-design-v2.md`](../docs/game-design-v2.md) and is treated as the upstream product
vision. Everything in `.spec/` refines that vision into something buildable, and records every
decision made along the way.

## Documents

| Document | Purpose | Changes when |
|---|---|---|
| [constitution.md](constitution.md) | Non-negotiable engineering principles | Rarely, by explicit decision |
| [spec.md](spec.md) | *What* the prototype does: scope, user stories, functional requirements, acceptance criteria | Scope changes |
| [plan.md](plan.md) | *How* it is built: solution layout, architecture, data flow, tech choices | Architecture changes |
| [design/](design/) | Deep dives per subsystem (genomes, fusion, simulation, UI, content) | Subsystem rules change |
| [tasks.md](tasks.md) | Task breakdown of the plan into phases with IDs, dependencies and done criteria | Plan changes |
| [task-specific-plans/](task-specific-plans/) | Findings, options and reasoning behind one large task | While that task is planned |
| [backlog.md](backlog.md) | **Single source of truth for task status**, including future work | Every work session |
| [decisions.md](decisions.md) | Decision log (ADR-lite) for everything the design doc left open | Any time a decision is made |
| [progress.md](progress.md) | Session-by-session progress journal | End of every session |

### Design deep dives

| File | Covers |
|---|---|
| [design/architecture.md](design/architecture.md) | Layers, MCP/MVP split, composition vs inheritance map |
| [design/genome-system.md](design/genome-system.md) | Genome data model, compatibility lists, cost and chimeric level |
| [design/fusion-algorithm.md](design/fusion-algorithm.md) | Step-by-step fusion pipeline, parameters, evaluation and scoring |
| [design/simulation.md](design/simulation.md) | Headless combat simulation, entities, triggers, loop guard, scenarios |
| [design/ui.md](design/ui.md) | Screens, flows, controls for the raylib front end |
| [design/content.md](design/content.md) | Genome catalog and base monster roster for the prototype |

## Workflow

1. **Spec first.** New behaviour starts as a requirement in `spec.md` (FR-xxx) or a design change in `design/`.
2. **Decide in writing.** Anything not answered by the game design gets an entry in `decisions.md` (D-xxx).
3. **Plan and break down.** Architecture-impacting work updates `plan.md`; work is broken into tasks in `tasks.md`.
4. **Track in the backlog.** Each task has one row in `backlog.md`; its status there is authoritative.
5. **Implement with tests.** Core rules get unit tests; balance questions get Lab runs.
6. **Log progress.** Each session appends to `progress.md`.

Project skills for recurring workflows live in [`.claude/skills/`](../.claude/skills/).
