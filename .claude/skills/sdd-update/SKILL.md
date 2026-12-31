---
name: sdd-update
description: Keep the Chimera spec-driven docs in sync at the start/end of a work session (backlog status, decisions, progress, tasks).
---

# SDD update

At the **start** of a session: read `.spec/backlog.md` and the newest `.spec/progress.md` entry.

When **scope changes**: edit `.spec/spec.md` (add FR-xx / AC-x), then `.spec/plan.md` or the relevant
`.spec/design/*.md`, then add tasks to `.spec/tasks.md` (new stable T-xxx IDs) and rows to `backlog.md`.

When **deciding** something the game design doc leaves open: append `D-xxx` to `.spec/decisions.md`
(never renumber; supersede with a new entry that references the old one).

At the **end** of a session:
1. Set statuses in `.spec/backlog.md` (authoritative).
2. Prepend an entry to `.spec/progress.md`: done, decisions, findings, next.
3. Promote any new ideas to `BL-xxx` rows in the backlog.
